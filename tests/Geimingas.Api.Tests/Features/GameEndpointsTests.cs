using System.Net;
using System.Net.Http.Json;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts;
using Geimingas.Contracts.Auth;
using Geimingas.Contracts.Games;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class GameEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _guest = factory.CreateClient();
    private HttpClient _owner = null!;
    private int _genreId;

    public async Task InitializeAsync()
    {
        _owner = await factory.CreateClientAsAsync(UserRole.Member);
        _genreId = await factory.AddGenreAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static GameRequest NewGame(string title = "Baldur's Gate 3") =>
        new(title, "Vaidmenų žaidimas pagal D&D taisykles.", "Larian Studios", new DateOnly(2023, 8, 3), "https://example.com/bg3.jpg");

    private static string GamesPath(int genreId) => $"/api/genres/{genreId}/games";

    private async Task<GameResponse> CreateGameAsync(GameRequest? request = null, int? genreId = null, HttpClient? client = null)
    {
        var response = await (client ?? _owner).PostAsJsonAsync(GamesPath(genreId ?? _genreId), request ?? NewGame());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GameResponse>())!;
    }

    private async Task<PagedResponse<GameResponse>> ListAsync(string query = "") =>
        (await _guest.GetFromJsonAsync<PagedResponse<GameResponse>>($"{GamesPath(_genreId)}{query}"))!;

    // --- Create ---

    [Fact]
    public async Task Member_creates_a_game_and_gets_201_with_its_location()
    {
        var response = await _owner.PostAsJsonAsync(GamesPath(_genreId), NewGame());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<GameResponse>();
        Assert.Equal($"/api/genres/{_genreId}/games/{created!.Id}", response.Headers.Location?.OriginalString);

        var fetched = await _guest.GetFromJsonAsync<GameResponse>(response.Headers.Location);
        var me = await _owner.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal("Baldur's Gate 3", fetched!.Title);
        Assert.Equal("Larian Studios", fetched.Developer);
        Assert.Equal(new DateOnly(2023, 8, 3), fetched.ReleaseDate);
        Assert.Equal(_genreId, fetched.GenreId);
        Assert.Equal(me!.UserName, fetched.CreatedBy);
    }

    [Fact]
    public async Task Create_in_unknown_genre_returns_404()
    {
        var response = await _owner.PostAsJsonAsync(GamesPath(999999), NewGame());

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_with_empty_title_returns_422()
    {
        var response = await _owner.PostAsJsonAsync(GamesPath(_genreId), NewGame(title: ""));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_with_a_cover_that_is_not_a_web_url_returns_422()
    {
        var response = await _owner.PostAsJsonAsync(GamesPath(_genreId), NewGame() with { CoverImageUrl = "C:/paveiksliukas.jpg" });

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_by_guest_returns_401()
    {
        var response = await _guest.PostAsJsonAsync(GamesPath(_genreId), NewGame());

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    // --- Get ---

    [Fact]
    public async Task Get_game_through_a_different_genre_returns_404()
    {
        var game = await CreateGameAsync();
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _guest.GetAsync($"{GamesPath(otherGenreId)}/{game.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_unknown_game_returns_404()
    {
        var response = await _guest.GetAsync($"{GamesPath(_genreId)}/999999");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Game_reports_its_average_score_and_review_count()
    {
        var game = await CreateGameAsync();
        await factory.AddReviewsAsync(game.Id, 8, 9, 10);

        var fetched = await _guest.GetFromJsonAsync<GameResponse>($"{GamesPath(_genreId)}/{game.Id}");

        Assert.Equal(9.0, fetched!.AverageScore);
        Assert.Equal(3, fetched.ReviewCount);
    }

    [Fact]
    public async Task Game_without_reviews_has_no_average_score()
    {
        var game = await CreateGameAsync();

        Assert.Null(game.AverageScore);
        Assert.Equal(0, game.ReviewCount);
    }

    [Fact]
    public async Task Game_links_to_itself_its_genre_and_its_reviews()
    {
        var game = await CreateGameAsync();
        var self = $"{GamesPath(_genreId)}/{game.Id}";

        Assert.Contains(game.Links, l => l is { Rel: "self", Method: "GET" } && l.Href == self);
        Assert.Contains(game.Links, l => l is { Rel: "genre", Method: "GET" } && l.Href == $"/api/genres/{_genreId}");
        Assert.Contains(game.Links, l => l is { Rel: "reviews", Method: "GET" } && l.Href == $"{self}/reviews");
    }

    public static TheoryData<UserRole?, bool> LinkViewers => new()
    {
        { null, false },             // guest
        { UserRole.Member, false },  // a member who does not own the game
        { UserRole.Admin, true },
    };

    [Theory]
    [MemberData(nameof(LinkViewers))]
    public async Task Update_and_delete_links_are_only_shown_to_the_owner_and_admins(UserRole? viewerRole, bool expected)
    {
        var game = await CreateGameAsync();
        var viewer = viewerRole is null ? _guest : await factory.CreateClientAsAsync(viewerRole.Value);

        var fetched = await viewer.GetFromJsonAsync<GameResponse>($"{GamesPath(_genreId)}/{game.Id}");

        Assert.Equal(expected, fetched!.Links.Any(l => l is { Rel: "update", Method: "PUT" }));
        Assert.Equal(expected, fetched.Links.Any(l => l is { Rel: "delete", Method: "DELETE" }));
    }

    [Fact]
    public async Task Owner_gets_update_and_delete_links()
    {
        var game = await CreateGameAsync();

        Assert.Contains(game.Links, l => l.Rel == "update");
        Assert.Contains(game.Links, l => l.Rel == "delete");
    }

    // --- List ---

    [Fact]
    public async Task List_in_unknown_genre_returns_404()
    {
        var response = await _guest.GetAsync(GamesPath(999999));

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_contains_only_the_games_of_that_genre_in_title_order()
    {
        await CreateGameAsync(NewGame("Witcher 3"));
        await CreateGameAsync(NewGame("Elden Ring"));
        await CreateGameAsync(NewGame("Kitas žanras"), genreId: await factory.AddGenreAsync());

        var page = await ListAsync();

        Assert.Equal(new[] { "Elden Ring", "Witcher 3" }, page.Items.Select(g => g.Title));
    }

    [Fact]
    public async Task List_is_paged()
    {
        foreach (var title in new[] { "A", "B", "C" })
        {
            await CreateGameAsync(NewGame(title));
        }

        var page = await ListAsync("?pageSize=2");

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }

    [Fact]
    public async Task List_filters_by_title()
    {
        await CreateGameAsync(NewGame("Dark Souls"));
        await CreateGameAsync(NewGame("Hollow Knight"));

        var page = await ListAsync("?search=souls");

        Assert.Equal(new[] { "Dark Souls" }, page.Items.Select(g => g.Title));
    }

    [Fact]
    public async Task List_filters_by_developer()
    {
        await CreateGameAsync(NewGame("Hades") with { Developer = "Supergiant Games" });
        await CreateGameAsync(NewGame("Celeste") with { Developer = "Maddy Makes Games" });

        var page = await ListAsync("?developer=supergiant");

        Assert.Equal(new[] { "Hades" }, page.Items.Select(g => g.Title));
    }

    [Fact]
    public async Task List_filters_by_release_date_range()
    {
        await CreateGameAsync(NewGame("Senas") with { ReleaseDate = new DateOnly(2010, 1, 1) });
        await CreateGameAsync(NewGame("Vidutinis") with { ReleaseDate = new DateOnly(2018, 6, 15) });
        await CreateGameAsync(NewGame("Naujas") with { ReleaseDate = new DateOnly(2024, 1, 1) });

        var page = await ListAsync("?releasedFrom=2015-01-01&releasedTo=2020-12-31");

        Assert.Equal(new[] { "Vidutinis" }, page.Items.Select(g => g.Title));
    }

    [Fact]
    public async Task List_filters_by_minimum_average_score()
    {
        var good = await CreateGameAsync(NewGame("Geras"));
        var bad = await CreateGameAsync(NewGame("Prastas"));
        await CreateGameAsync(NewGame("Neįvertintas"));
        await factory.AddReviewsAsync(good.Id, 9, 8);
        await factory.AddReviewsAsync(bad.Id, 3, 4);

        var page = await ListAsync("?minScore=7.5");

        Assert.Equal(new[] { "Geras" }, page.Items.Select(g => g.Title));
    }

    // --- Update ---

    [Fact]
    public async Task Owner_updates_the_game()
    {
        var game = await CreateGameAsync();

        var response = await _owner.PutAsJsonAsync($"{GamesPath(_genreId)}/{game.Id}", NewGame("Atnaujintas") with { Developer = null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await _guest.GetFromJsonAsync<GameResponse>($"{GamesPath(_genreId)}/{game.Id}");
        Assert.Equal("Atnaujintas", fetched!.Title);
        Assert.Null(fetched.Developer);
        Assert.NotNull(fetched.UpdatedAt);
    }

    [Fact]
    public async Task Another_member_cannot_update_the_game()
    {
        var game = await CreateGameAsync();
        var stranger = await factory.CreateClientAsAsync(UserRole.Member);

        var response = await stranger.PutAsJsonAsync($"{GamesPath(_genreId)}/{game.Id}", NewGame("Pavogtas"));

        ProblemAssert.IsProblem(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_can_update_any_game()
    {
        var game = await CreateGameAsync();
        var admin = await factory.CreateClientAsAsync(UserRole.Admin);

        var response = await admin.PutAsJsonAsync($"{GamesPath(_genreId)}/{game.Id}", NewGame("Moderuotas"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_through_a_different_genre_returns_404()
    {
        var game = await CreateGameAsync();
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _owner.PutAsJsonAsync($"{GamesPath(otherGenreId)}/{game.Id}", NewGame());

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_with_empty_title_returns_422()
    {
        var game = await CreateGameAsync();

        var response = await _owner.PutAsJsonAsync($"{GamesPath(_genreId)}/{game.Id}", NewGame(title: ""));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    // --- Delete ---

    [Fact]
    public async Task Owner_deletes_the_game_and_its_reviews()
    {
        var game = await CreateGameAsync();
        await factory.AddReviewsAsync(game.Id, 7, 8);

        var response = await _owner.DeleteAsync($"{GamesPath(_genreId)}/{game.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _guest.GetAsync($"{GamesPath(_genreId)}/{game.Id}")).StatusCode);
        Assert.Equal(0, await factory.CountReviewsAsync(game.Id));
    }

    [Fact]
    public async Task Another_member_cannot_delete_the_game()
    {
        var game = await CreateGameAsync();
        var stranger = await factory.CreateClientAsAsync(UserRole.Member);

        var response = await stranger.DeleteAsync($"{GamesPath(_genreId)}/{game.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_can_delete_any_game()
    {
        var game = await CreateGameAsync();
        var admin = await factory.CreateClientAsAsync(UserRole.Admin);

        var response = await admin.DeleteAsync($"{GamesPath(_genreId)}/{game.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_through_a_different_genre_returns_404()
    {
        var game = await CreateGameAsync();
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _owner.DeleteAsync($"{GamesPath(otherGenreId)}/{game.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }
}
