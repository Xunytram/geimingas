using System.Net;
using System.Net.Http.Json;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Seed;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class SeedDataTests(ApiFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task SeedAsync()
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }

    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task Seeding_an_empty_database_adds_at_least_five_rows_to_each_hierarchy_table()
    {
        await SeedAsync();

        Assert.True(await QueryAsync(db => db.Genres.CountAsync()) >= 5);
        Assert.True(await QueryAsync(db => db.Games.CountAsync()) >= 5);
        Assert.True(await QueryAsync(db => db.Reviews.CountAsync()) >= 5);
    }

    [Fact]
    public async Task Every_seeded_genre_has_games_and_every_seeded_game_is_filled_in_and_reviewed()
    {
        await SeedAsync();

        Assert.False(await QueryAsync(db => db.Genres.AnyAsync(g => !g.Games.Any() || g.Description == null)));
        Assert.False(await QueryAsync(db => db.Games.AnyAsync(g =>
            g.Description == null || g.Developer == null || g.ReleaseDate == null || !g.Reviews.Any())));
    }

    [Fact]
    public async Task Seeding_twice_does_not_duplicate_data()
    {
        await SeedAsync();
        var genres = await QueryAsync(db => db.Genres.CountAsync());
        var reviews = await QueryAsync(db => db.Reviews.CountAsync());

        await SeedAsync();

        Assert.Equal(genres, await QueryAsync(db => db.Genres.CountAsync()));
        Assert.Equal(reviews, await QueryAsync(db => db.Reviews.CountAsync()));
    }

    [Theory]
    [InlineData("admin", "Admin")]
    [InlineData("tomas", "Member")]
    public async Task Demo_accounts_can_log_in_with_the_configured_password(string userName, string expectedRole)
    {
        await SeedAsync();
        var password = factory.Services.GetRequiredService<IOptions<SeedOptions>>().Value.DemoPassword;

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(expectedRole, auth!.User.Role);
    }
}
