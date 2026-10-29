using System.Net.Http.Json;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts.Dashboard;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class DashboardEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _guest = factory.CreateClient();

    // The dashboard summarises the whole database, so each test starts from an empty one.
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<DashboardResponse> GetDashboardAsync() =>
        (await _guest.GetFromJsonAsync<DashboardResponse>("/api/dashboard"))!;

    [Fact]
    public async Task Dashboard_counts_genres_games_reviews_and_users()
    {
        var genreId = await factory.AddGenreAsync();
        await factory.AddGenreAsync();
        var first = await factory.AddGameAsync(genreId);   // +1 user (owner)
        var second = await factory.AddGameAsync(genreId);  // +1 user
        await factory.AddGameAsync(genreId);               // +1 user
        await factory.AddReviewsAsync(first, 8, 9);        // +2 users
        await factory.AddReviewsAsync(second, 5, 6);       // +2 users

        var stats = (await GetDashboardAsync()).Stats;

        Assert.Equal(new DashboardStats(GenreCount: 2, GameCount: 3, ReviewCount: 4, UserCount: 7), stats);
    }

    [Fact]
    public async Task Top_rated_games_are_sorted_by_average_and_skip_games_without_reviews()
    {
        var genreId = await factory.AddGenreAsync("Strategijos");
        var good = await factory.AddGameAsync(genreId, "Civilization VI");
        var okay = await factory.AddGameAsync(genreId, "XCOM 2");
        await factory.AddGameAsync(genreId, "Neįvertintas");
        await factory.AddReviewsAsync(okay, 5, 6);
        await factory.AddReviewsAsync(good, 8, 9);

        var top = (await GetDashboardAsync()).TopRatedGames;

        Assert.Equal(new[] { "Civilization VI", "XCOM 2" }, top.Select(g => g.Title));
        Assert.Equal(new[] { 8.5, 5.5 }, top.Select(g => g.AverageScore));
        Assert.All(top, g => Assert.Equal("Strategijos", g.GenreName));
        Assert.Contains(top[0].Links, l => l.Rel == "self" && l.Href == $"/api/genres/{genreId}/games/{good}");
    }

    [Fact]
    public async Task Top_rated_games_are_limited_to_five()
    {
        var genreId = await factory.AddGenreAsync();
        for (var i = 0; i < 6; i++)
        {
            await factory.AddReviewsAsync(await factory.AddGameAsync(genreId), 7);
        }

        var top = (await GetDashboardAsync()).TopRatedGames;

        Assert.Equal(5, top.Count);
    }

    [Fact]
    public async Task Latest_reviews_are_the_five_newest_with_their_game_title()
    {
        var genreId = await factory.AddGenreAsync();
        var gameId = await factory.AddGameAsync(genreId, "Hades");
        await factory.AddReviewsAsync(gameId, 1, 2, 3, 4, 5, 6);

        var latest = (await GetDashboardAsync()).LatestReviews;

        Assert.Equal(new[] { 6, 5, 4, 3, 2 }, latest.Select(r => r.Score));
        Assert.All(latest, r => Assert.Equal("Hades", r.GameTitle));
        Assert.All(latest, r => Assert.False(string.IsNullOrEmpty(r.Author)));
        Assert.Contains(latest[0].Links, l => l.Rel == "game" && l.Href == $"/api/genres/{genreId}/games/{gameId}");
    }

    [Fact]
    public async Task Dashboard_links_to_the_genre_list()
    {
        var dashboard = await GetDashboardAsync();

        Assert.Contains(dashboard.Links, l => l is { Rel: "self", Href: "/api/dashboard", Method: "GET" });
        Assert.Contains(dashboard.Links, l => l is { Rel: "genres", Href: "/api/genres", Method: "GET" });
    }
}
