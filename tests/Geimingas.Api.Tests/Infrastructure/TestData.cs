using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Geimingas.Api.Tests.Infrastructure;

/// <summary>Inserts rows straight into the database for test setup.</summary>
public static class TestData
{
    public static async Task AddGamesAsync(this ApiFactory factory, int genreId, int count)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var id = Guid.NewGuid().ToString("N");
        var owner = new User
        {
            UserName = $"user-{id[..12]}",
            Email = $"{id}@test.lt",
            PasswordHash = "not-a-real-hash",
            CreatedAt = DateTimeOffset.UtcNow,
        };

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
}
