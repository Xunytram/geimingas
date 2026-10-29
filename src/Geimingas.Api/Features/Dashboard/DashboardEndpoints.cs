using Geimingas.Api.Data;
using Geimingas.Contracts;
using Geimingas.Contracts.Dashboard;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Features.Dashboard;

/// <summary>
/// The home page summary. Unlike the CRUD endpoints, its response is assembled from
/// several entities at once: genres, games, reviews and users.
/// </summary>
public static class DashboardEndpoints
{
    public const int TopRatedCount = 5;
    public const int LatestReviewCount = 5;

    public static void MapDashboardEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/dashboard", Get)
            .WithTags("Pagrindinis puslapis")
            .WithSummary("Pagrindinio puslapio duomenys")
            .WithDescription($"Statistika, {TopRatedCount} geriausiai įvertinti žaidimai (su žanru) ir {LatestReviewCount} naujausi atsiliepimai (su žaidimu ir autoriumi).");
    }

    private static async Task<Ok<DashboardResponse>> Get(AppDbContext db, CancellationToken ct)
    {
        var stats = new DashboardStats(
            GenreCount: await db.Genres.CountAsync(ct),
            GameCount: await db.Games.CountAsync(ct),
            ReviewCount: await db.Reviews.CountAsync(ct),
            UserCount: await db.Users.CountAsync(ct));

        var topRated = await db.Games
            .Where(g => g.Reviews.Any())
            .Select(g => new
            {
                g.Id,
                g.GenreId,
                GenreName = g.Genre.Name,
                g.Title,
                g.CoverImageUrl,
                AverageScore = g.Reviews.Average(r => r.Score),
                ReviewCount = g.Reviews.Count,
            })
            .OrderByDescending(g => g.AverageScore).ThenByDescending(g => g.ReviewCount).ThenBy(g => g.Title)
            .Take(TopRatedCount)
            .ToListAsync(ct);

        var latest = await db.Reviews
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(LatestReviewCount)
            .Select(r => new
            {
                r.Id,
                r.Game.GenreId,
                r.GameId,
                GameTitle = r.Game.Title,
                Author = r.Author.UserName,
                r.Score,
                r.Title,
                r.CreatedAt,
            })
            .ToListAsync(ct);

        return TypedResults.Ok(new DashboardResponse(
            stats,
            topRated
                .Select(g => new TopRatedGame(
                    g.Id, g.GenreId, g.GenreName, g.Title, g.CoverImageUrl, g.AverageScore, g.ReviewCount,
                    [new Link("self", GameHref(g.GenreId, g.Id), "GET")]))
                .ToList(),
            latest
                .Select(r => new LatestReview(
                    r.Id, r.GenreId, r.GameId, r.GameTitle, r.Author, r.Score, r.Title, r.CreatedAt,
                    [
                        new Link("self", $"{GameHref(r.GenreId, r.GameId)}/reviews/{r.Id}", "GET"),
                        new Link("game", GameHref(r.GenreId, r.GameId), "GET"),
                    ]))
                .ToList(),
            [
                new Link("self", "/api/dashboard", "GET"),
                new Link("genres", "/api/genres", "GET"),
            ]));
    }

    private static string GameHref(int genreId, int gameId) => $"/api/genres/{genreId}/games/{gameId}";
}
