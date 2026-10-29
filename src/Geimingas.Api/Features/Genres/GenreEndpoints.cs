using System.Security.Claims;
using Geimingas.Api.Common;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts;
using Geimingas.Contracts.Genres;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Features.Genres;

public static class GenreEndpoints
{
    public static void MapGenreEndpoints(this IEndpointRouteBuilder api)
    {
        var genres = api.MapGroup("/genres").WithTags("Žanrai");

        genres.MapGet("/", List)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithSummary("Žanrų sąrašas")
            .WithDescription("Grąžina žanrų puslapį, surikiuotą pagal pavadinimą. `search` filtruoja pagal pavadinimo dalį (neskiriant didžiųjų raidžių).");

        genres.MapGet("/{genreId:int}", Get)
            .WithSummary("Žanro informacija");

        genres.MapPost("/", Create)
            .RequireLogin(Policies.Admin)
            .WithValidation<GenreRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Sukurti žanrą");

        genres.MapPut("/{genreId:int}", Update)
            .RequireLogin(Policies.Admin)
            .WithValidation<GenreRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Atnaujinti žanrą");

        genres.MapDelete("/{genreId:int}", Delete)
            .RequireLogin(Policies.Admin)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Pašalinti žanrą")
            .WithDescription("Žanro, kuriame yra žaidimų, pašalinti negalima (409).");
    }

    public record ListQuery(string? Search, int Page = Paging.DefaultPage, int PageSize = Paging.DefaultPageSize);

    private static async Task<Ok<PagedResponse<GenreResponse>>> List(
        [AsParameters] ListQuery query, AppDbContext db, ClaimsPrincipal user, HttpRequest request, CancellationToken ct)
    {
        var genres = db.Genres.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            genres = genres.Where(g => g.Name.ToLower().Contains(search));
        }

        var page = await genres
            .OrderBy(g => g.Name).ThenBy(g => g.Id)
            .Select(g => ToResponse(g, g.Games.Count, user))
            .ToPagedResponseAsync(query.Page, query.PageSize, request, ct);

        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<GenreResponse>, NotFound>> Get(
        int genreId, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var genre = await db.Genres
            .Where(g => g.Id == genreId)
            .Select(g => ToResponse(g, g.Games.Count, user))
            .FirstOrDefaultAsync(ct);

        return genre is null ? TypedResults.NotFound() : TypedResults.Ok(genre);
    }

    private static async Task<Results<Created<GenreResponse>, ProblemHttpResult>> Create(
        GenreRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await db.Genres.AnyAsync(g => g.Name == name, ct))
        {
            return NameTaken(name);
        }

        var genre = new Genre
        {
            Name = name,
            Description = request.Description.NullIfBlank(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Genres.Add(genre);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(SelfHref(genre.Id), ToResponse(genre, gameCount: 0, user));
    }

    private static async Task<Results<Ok<GenreResponse>, NotFound, ProblemHttpResult>> Update(
        int genreId, GenreRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var genre = await db.Genres.FindAsync([genreId], ct);
        if (genre is null)
        {
            return TypedResults.NotFound();
        }

        var name = request.Name.Trim();
        if (await db.Genres.AnyAsync(g => g.Name == name && g.Id != genreId, ct))
        {
            return NameTaken(name);
        }

        genre.Name = name;
        genre.Description = request.Description.NullIfBlank();
        await db.SaveChangesAsync(ct);

        var gameCount = await db.Games.CountAsync(g => g.GenreId == genreId, ct);
        return TypedResults.Ok(ToResponse(genre, gameCount, user));
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Delete(
        int genreId, AppDbContext db, CancellationToken ct)
    {
        var genre = await db.Genres.FindAsync([genreId], ct);
        if (genre is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Games.AnyAsync(g => g.GenreId == genreId, ct))
        {
            return Problems.Conflict("Žanro, kuriame yra žaidimų, pašalinti negalima.");
        }

        db.Genres.Remove(genre);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static GenreResponse ToResponse(Genre genre, int gameCount, ClaimsPrincipal user) =>
        new(genre.Id, genre.Name, genre.Description, gameCount, genre.CreatedAt, Links(genre.Id, user));

    private static string SelfHref(int genreId) => $"/api/genres/{genreId}";

    /// <summary>Update and delete links are only offered to users who are allowed to use them.</summary>
    private static List<Link> Links(int genreId, ClaimsPrincipal user)
    {
        var links = new List<Link>
        {
            new("self", SelfHref(genreId), "GET"),
            new("games", $"{SelfHref(genreId)}/games", "GET"),
        };
        if (user.IsAdmin())
        {
            links.Add(new("update", SelfHref(genreId), "PUT"));
            links.Add(new("delete", SelfHref(genreId), "DELETE"));
        }
        return links;
    }

    private static ProblemHttpResult NameTaken(string name) =>
        Problems.Conflict($"Žanras pavadinimu „{name}“ jau egzistuoja.");
}
