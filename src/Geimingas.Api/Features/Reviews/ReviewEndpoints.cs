using System.Security.Claims;
using Geimingas.Api.Common;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts;
using Geimingas.Contracts.Reviews;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Features.Reviews;

public static class ReviewEndpoints
{
    public static void MapReviewEndpoints(this IEndpointRouteBuilder api)
    {
        var reviews = api.MapGroup("/genres/{genreId:int}/games/{gameId:int}/reviews").WithTags("Atsiliepimai");

        reviews.MapGet("/", List)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithSummary("Žaidimo atsiliepimų sąrašas")
            .WithDescription("Grąžina žaidimo atsiliepimų puslapį, naujausi pirmi. Filtrai: `minScore`, `maxScore`.");

        reviews.MapGet("/{reviewId:int}", Get)
            .WithSummary("Atsiliepimas");

        reviews.MapPost("/", Create)
            .RequireLogin(Policies.Member)
            .WithValidation<ReviewRequest>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Parašyti atsiliepimą")
            .WithDescription("Vienas narys gali parašyti tik vieną atsiliepimą tam pačiam žaidimui (kitaip 409).");

        reviews.MapPut("/{reviewId:int}", Update)
            .RequireLogin(Policies.Member)
            .WithValidation<ReviewRequest>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .WithSummary("Atnaujinti atsiliepimą")
            .WithDescription("Gali tik atsiliepimo autorius arba administratorius.");

        reviews.MapDelete("/{reviewId:int}", Delete)
            .RequireLogin(Policies.Member)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .WithSummary("Pašalinti atsiliepimą")
            .WithDescription("Gali tik atsiliepimo autorius arba administratorius.");
    }

    public record ListQuery(
        int? MinScore,
        int? MaxScore,
        int Page = Paging.DefaultPage,
        int PageSize = Paging.DefaultPageSize);

    private static async Task<Results<Ok<PagedResponse<ReviewResponse>>, NotFound>> List(
        int genreId, int gameId, [AsParameters] ListQuery query, AppDbContext db, ClaimsPrincipal user, HttpRequest request, CancellationToken ct)
    {
        if (!await GameExistsAsync(db, genreId, gameId, ct))
        {
            return TypedResults.NotFound();
        }

        var reviews = db.Reviews.Where(r => r.GameId == gameId);
        if (query.MinScore is { } minScore)
        {
            reviews = reviews.Where(r => r.Score >= minScore);
        }
        if (query.MaxScore is { } maxScore)
        {
            reviews = reviews.Where(r => r.Score <= maxScore);
        }

        var page = await reviews
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .SelectResponses(genreId, user)
            .ToPagedResponseAsync(query.Page, query.PageSize, request, ct);

        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<ReviewResponse>, NotFound>> Get(
        int genreId, int gameId, int reviewId, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var review = await LoadResponseAsync(db, genreId, gameId, reviewId, user, ct);
        return review is null ? TypedResults.NotFound() : TypedResults.Ok(review);
    }

    private static async Task<Results<Created<ReviewResponse>, NotFound, ProblemHttpResult>> Create(
        int genreId, int gameId, ReviewRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!await GameExistsAsync(db, genreId, gameId, ct))
        {
            return TypedResults.NotFound();
        }

        var authorId = user.GetUserId();
        if (await db.Reviews.AnyAsync(r => r.GameId == gameId && r.AuthorId == authorId, ct))
        {
            return Problems.Conflict("Šį žaidimą jau įvertinote. Galite redaguoti savo atsiliepimą.");
        }

        var review = new Review
        {
            GameId = gameId,
            AuthorId = authorId,
            Title = request.Title.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        Apply(request, review);
        db.Reviews.Add(review);
        await db.SaveChangesAsync(ct);

        var response = await LoadResponseAsync(db, genreId, gameId, review.Id, user, ct);
        return TypedResults.Created(SelfHref(genreId, gameId, review.Id), response);
    }

    private static async Task<Results<Ok<ReviewResponse>, NotFound, ProblemHttpResult>> Update(
        int genreId, int gameId, int reviewId, ReviewRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var review = await FindAsync(db, genreId, gameId, reviewId, ct);
        if (review is null)
        {
            return TypedResults.NotFound();
        }
        if (!user.CanModify(review.AuthorId))
        {
            return Problems.Forbidden("Redaguoti galite tik savo atsiliepimus.");
        }

        Apply(request, review);
        review.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok((await LoadResponseAsync(db, genreId, gameId, reviewId, user, ct))!);
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> Delete(
        int genreId, int gameId, int reviewId, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var review = await FindAsync(db, genreId, gameId, reviewId, ct);
        if (review is null)
        {
            return TypedResults.NotFound();
        }
        if (!user.CanModify(review.AuthorId))
        {
            return Problems.Forbidden("Šalinti galite tik savo atsiliepimus.");
        }

        db.Reviews.Remove(review);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static void Apply(ReviewRequest request, Review review)
    {
        review.Score = request.Score;
        review.Title = request.Title.Trim();
        review.Body = request.Body.NullIfBlank();
    }

    private static Task<bool> GameExistsAsync(AppDbContext db, int genreId, int gameId, CancellationToken ct) =>
        db.Games.AnyAsync(g => g.Id == gameId && g.GenreId == genreId, ct);

    /// <summary>The review, but only if the whole URL chain matches: genre → game → review.</summary>
    private static IQueryable<Review> InScope(AppDbContext db, int genreId, int gameId, int reviewId) =>
        db.Reviews.Where(r => r.Id == reviewId && r.GameId == gameId && r.Game.GenreId == genreId);

    private static Task<Review?> FindAsync(AppDbContext db, int genreId, int gameId, int reviewId, CancellationToken ct) =>
        InScope(db, genreId, gameId, reviewId).FirstOrDefaultAsync(ct);

    private static Task<ReviewResponse?> LoadResponseAsync(
        AppDbContext db, int genreId, int gameId, int reviewId, ClaimsPrincipal user, CancellationToken ct) =>
        InScope(db, genreId, gameId, reviewId).SelectResponses(genreId, user).FirstOrDefaultAsync(ct);

    private static IQueryable<ReviewResponse> SelectResponses(this IQueryable<Review> reviews, int genreId, ClaimsPrincipal user) =>
        reviews.Select(r => ToResponse(r, r.Author.UserName, genreId, user));

    private static ReviewResponse ToResponse(Review review, string author, int genreId, ClaimsPrincipal user) =>
        new(
            review.Id,
            review.GameId,
            review.Score,
            review.Title,
            review.Body,
            review.AuthorId,
            author,
            review.CreatedAt,
            review.UpdatedAt,
            Links(review, genreId, user));

    private static string GameHref(int genreId, int gameId) => $"/api/genres/{genreId}/games/{gameId}";

    private static string SelfHref(int genreId, int gameId, int reviewId) => $"{GameHref(genreId, gameId)}/reviews/{reviewId}";

    /// <summary>Update and delete links are only offered to the author and admins.</summary>
    private static List<Link> Links(Review review, int genreId, ClaimsPrincipal user)
    {
        var self = SelfHref(genreId, review.GameId, review.Id);
        var links = new List<Link>
        {
            new("self", self, "GET"),
            new("game", GameHref(genreId, review.GameId), "GET"),
        };
        if (user.CanModify(review.AuthorId))
        {
            links.Add(new("update", self, "PUT"));
            links.Add(new("delete", self, "DELETE"));
        }
        return links;
    }
}
