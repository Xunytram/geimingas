using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Geimingas.Api.Tests.Infrastructure;

/// <summary>Inserts rows straight into the database for test setup.</summary>
public static class TestData
{
    /// <summary>
    /// Deletes every row. Safe because all tests share one collection and run one at a time;
    /// only tests that need exact totals (dashboard, seeding) call this.
    /// </summary>
    public static async Task ResetDatabaseAsync(this ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """TRUNCATE "Reviews", "Games", "Genres", "RefreshTokens", "Users" RESTART IDENTITY CASCADE""");
    }

    public static async Task<int> AddGenreAsync(this ApiFactory factory, string? name = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var genre = new Genre { Name = name ?? $"Žanras {Guid.NewGuid():N}", CreatedAt = DateTimeOffset.UtcNow };
        db.Genres.Add(genre);
        await db.SaveChangesAsync();
        return genre.Id;
    }

    public static async Task<int> AddGameAsync(this ApiFactory factory, int genreId, string? title = null)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var game = new Game
        {
            GenreId = genreId,
            Title = title ?? $"Žaidimas {Guid.NewGuid():N}",
            CreatedBy = NewUser(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Games.Add(game);
        await db.SaveChangesAsync();
        return game.Id;
    }

    public static async Task AddGamesAsync(this ApiFactory factory, int genreId, int count)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var owner = NewUser();
        for (var i = 1; i <= count; i++)
        {
            db.Games.Add(new Game
            {
                GenreId = genreId,
                Title = $"Žaidimas {i}",
                CreatedBy = owner,
                CreatedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Adds one review per score, each written by a different new user.</summary>
    public static async Task AddReviewsAsync(this ApiFactory factory, int gameId, params int[] scores)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (var score in scores)
        {
            db.Reviews.Add(new Review
            {
                GameId = gameId,
                Author = NewUser(),
                Score = score,
                Title = $"Įvertinimas {score}",
                CreatedAt = DateTimeOffset.UtcNow,
            });
        }

        await db.SaveChangesAsync();
    }

    public static async Task<int> CountReviewsAsync(this ApiFactory factory, int gameId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Reviews.CountAsync(r => r.GameId == gameId);
    }

    private static User NewUser()
    {
        var id = Guid.NewGuid().ToString("N");
        return new User
        {
            UserName = $"user-{id[..12]}",
            Email = $"{id}@test.lt",
            PasswordHash = "not-a-real-hash",
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }
}
