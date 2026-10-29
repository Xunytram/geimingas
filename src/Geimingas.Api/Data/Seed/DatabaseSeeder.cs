using Geimingas.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Geimingas.Api.Data.Seed;

/// <summary>
/// Fills an empty database with the demo content from <see cref="SeedData"/>.
/// Does nothing if any users or genres already exist, so it is safe to run on every startup.
/// </summary>
public class DatabaseSeeder(
    AppDbContext db,
    IPasswordHasher<User> hasher,
    IOptions<SeedOptions> options,
    TimeProvider time,
    ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct) || await db.Genres.AnyAsync(ct))
        {
            logger.LogInformation("Database already has data, skipping seeding.");
            return;
        }

        var now = time.GetUtcNow();

        var users = SeedData.Users.ToDictionary(u => u.UserName, u =>
        {
            var user = new User
            {
                UserName = u.UserName,
                Email = $"{u.UserName}@geimingas.lt",
                PasswordHash = "",
                Role = u.Role,
                CreatedAt = now.AddDays(-120),
            };
            user.PasswordHash = hasher.HashPassword(user, options.Value.DemoPassword);
            return user;
        });

        var genres = SeedData.Genres.ToDictionary(g => g.Name, g => new Genre
        {
            Name = g.Name,
            Description = g.Description,
            CreatedAt = now.AddDays(-90),
        });

        // Spread creation dates so lists sorted by date look natural.
        var games = SeedData.Games.Select((g, i) => new Game
        {
            Genre = genres[g.Genre],
            Title = g.Title,
            Developer = g.Developer,
            ReleaseDate = g.ReleaseDate,
            Description = g.Description,
            CoverImageUrl = SeedData.SteamCoverUrl(g.SteamAppId),
            CreatedBy = users[g.AddedBy],
            CreatedAt = now.AddDays(-80 + i),
        }).ToDictionary(g => g.Title);

        // SeedData lists reviews grouped by author. Stepping through them 11 at a time
        // (a full permutation of 35) mixes the authors when sorted by date.
        var reviewCount = SeedData.Reviews.Length;
        var reviews = SeedData.Reviews.Select((r, i) => new Review
        {
            Game = games[r.Game],
            Author = users[r.Author],
            Score = r.Score,
            Title = r.Title,
            Body = r.Body,
            CreatedAt = now.AddHours(-13 * (reviewCount - (i * 11 % reviewCount))),
        });

        db.Users.AddRange(users.Values);
        db.Genres.AddRange(genres.Values);
        db.Games.AddRange(games.Values);
        db.Reviews.AddRange(reviews);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Seeded {Users} users, {Genres} genres, {Games} games and {Reviews} reviews.",
            users.Count, genres.Count, games.Count, SeedData.Reviews.Length);
    }
}
