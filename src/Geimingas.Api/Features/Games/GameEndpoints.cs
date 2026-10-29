using System.Security.Claims;
using Geimingas.Api.Common;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts;
using Geimingas.Contracts.Games;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Features.Games;

public static class GameEndpoints
{
    public static void MapGameEndpoints(this IEndpointRouteBuilder api)
    {
        var games = api.MapGroup("/genres/{genreId:int}/games").WithTags("Žaidimai");

        games.MapGet("/", List)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithSummary("Žanro žaidimų sąrašas")
            .WithDescription("Grąžina žanro žaidimų puslapį, surikiuotą pagal pavadinimą. Filtrai: `search` (pavadinimas), `developer`, `releasedFrom`, `releasedTo` (YYYY-MM-DD), `minScore` (mažiausias vidutinis įvertinimas).");

        games.MapGet("/{gameId:int}", Get)
            .WithSummary("Žaidimo informacija");

        games.MapPost("/", Create)
            .RequireLogin(Policies.Member)
            .WithValidation<GameRequest>()
            .WithSummary("Pridėti žaidimą");

        games.MapPut("/{gameId:int}", Update)
            .RequireLogin(Policies.Member)
            .WithValidation<GameRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .WithSummary("Atnaujinti žaidimą")
            .WithDescription("Gali tik žaidimą pridėjęs narys arba administratorius.");

        games.MapDelete("/{gameId:int}", Delete)
            .RequireLogin(Policies.Member)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .WithSummary("Pašalinti žaidimą")
            .WithDescription("Gali tik žaidimą pridėjęs narys arba administratorius. Kartu pašalinami ir visi žaidimo atsiliepimai.");
    }

    public record ListQuery(
        string? Search,
        string? Developer,
        DateOnly? ReleasedFrom,
        DateOnly? ReleasedTo,
        double? MinScore,
        int Page = Paging.DefaultPage,
        int PageSize = Paging.DefaultPageSize);

    private static async Task<Results<Ok<PagedResponse<GameResponse>>, NotFound>> List(
        int genreId, [AsParameters] ListQuery query, AppDbContext db, ClaimsPrincipal user, HttpRequest request, CancellationToken ct)
    {
        if (!await db.Genres.AnyAsync(g => g.Id == genreId, ct))
        {
            return TypedResults.NotFound();
        }

        var games = db.Games.Where(g => g.GenreId == genreId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            games = games.Where(g => g.Title.ToLower().Contains(search));
        }
        if (!string.IsNullOrWhiteSpace(query.Developer))
        {
            var developer = query.Developer.Trim().ToLower();
            games = games.Where(g => g.Developer != null && g.Developer.ToLower().Contains(developer));
        }
        if (query.ReleasedFrom is { } from)
        {
            games = games.Where(g => g.ReleaseDate >= from);
        }
        if (query.ReleasedTo is { } to)
        {
            games = games.Where(g => g.ReleaseDate <= to);
        }
        if (query.MinScore is { } minScore)
        {
            games = games.Where(g => g.Reviews.Average(r => (double?)r.Score) >= minScore);
        }

        var page = await games
            .OrderBy(g => g.Title).ThenBy(g => g.Id)
            .SelectResponses(user)
            .ToPagedResponseAsync(query.Page, query.PageSize, request, ct);

        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<GameResponse>, NotFound>> Get(
        int genreId, int gameId, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var game = await LoadResponseAsync(db, genreId, gameId, user, ct);
        return game is null ? TypedResults.NotFound() : TypedResults.Ok(game);
    }

    private static async Task<Results<Created<GameResponse>, NotFound>> Create(
        int genreId, GameRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await db.Genres.AnyAsync(g => g.Id == genreId, ct))
        {
            return TypedResults.NotFound();
        }

        var game = new Game
        {
            GenreId = genreId,
            Title = request.Title.Trim(),
            CreatedById = user.GetUserId(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        Apply(request, game);
        db.Games.Add(game);
        await db.SaveChangesAsync(ct);

        var response = await LoadResponseAsync(db, genreId, game.Id, user, ct);
        return TypedResults.Created(SelfHref(genreId, game.Id), response);
    }

    private static async Task<Results<Ok<GameResponse>, NotFound, ProblemHttpResult>> Update(
        int genreId, int gameId, GameRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId && g.GenreId == genreId, ct);
        if (game is null)
        {
            return TypedResults.NotFound();
        }
        if (!user.CanModify(game.CreatedById))
        {
            return Problems.Forbidden("Redaguoti galite tik savo pridėtus žaidimus.");
        }

        Apply(request, game);
        game.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok((await LoadResponseAsync(db, genreId, gameId, user, ct))!);
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Delete(
        int genreId, int gameId, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId && g.GenreId == genreId, ct);
        if (game is null)
        {
            return TypedResults.NotFound();
        }
        if (!user.CanModify(game.CreatedById))
        {
            return Problems.Forbidden("Šalinti galite tik savo pridėtus žaidimus.");
        }

        // The database deletes the game's reviews too (ON DELETE CASCADE).
        db.Games.Remove(game);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static void Apply(GameRequest request, Game game)
    {
        game.Title = request.Title.Trim();
        game.Description = request.Description.NullIfBlank();
        game.Developer = request.Developer.NullIfBlank();
        game.ReleaseDate = request.ReleaseDate;
        game.CoverImageUrl = request.CoverImageUrl.NullIfBlank();
    }

    /// <summary>Loads one game with its rating stats, only if it belongs to the genre in the URL.</summary>
    private static Task<GameResponse?> LoadResponseAsync(
        AppDbContext db, int genreId, int gameId, ClaimsPrincipal user, CancellationToken ct) =>
        db.Games
            .Where(g => g.Id == gameId && g.GenreId == genreId)
            .SelectResponses(user)
            .FirstOrDefaultAsync(ct);

    private static IQueryable<GameResponse> SelectResponses(this IQueryable<Game> games, ClaimsPrincipal user) =>
        games.Select(g => ToResponse(
            g,
            g.CreatedBy.UserName,
            g.Reviews.Average(r => (double?)r.Score),
            g.Reviews.Count,
            user));

    private static GameResponse ToResponse(Game game, string createdBy, double? averageScore, int reviewCount, ClaimsPrincipal user) =>
        new(
            game.Id,
            game.GenreId,
            game.Title,
            game.Description,
            game.Developer,
            game.ReleaseDate,
            game.CoverImageUrl,
            averageScore,
            reviewCount,
            game.CreatedById,
            createdBy,
            game.CreatedAt,
            game.UpdatedAt,
            Links(game, user));

    private static string SelfHref(int genreId, int gameId) => $"/api/genres/{genreId}/games/{gameId}";

    /// <summary>Update and delete links are only offered to the owner and admins.</summary>
    private static List<Link> Links(Game game, ClaimsPrincipal user)
    {
        var self = SelfHref(game.GenreId, game.Id);
        var links = new List<Link>
        {
            new("self", self, "GET"),
            new("genre", $"/api/genres/{game.GenreId}", "GET"),
            new("reviews", $"{self}/reviews", "GET"),
        };
        if (user.CanModify(game.CreatedById))
        {
            links.Add(new("update", self, "PUT"));
            links.Add(new("delete", self, "DELETE"));
        }
        return links;
    }
}
