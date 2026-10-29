using System.Net;
using System.Net.Http.Json;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts;
using Geimingas.Contracts.Auth;
using Geimingas.Contracts.Reviews;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class ReviewEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _guest = factory.CreateClient();
    private HttpClient _author = null!;
    private int _genreId;
    private int _gameId;

    public async Task InitializeAsync()
    {
        _author = await factory.CreateClientAsAsync(UserRole.Member);
        _genreId = await factory.AddGenreAsync();
        _gameId = await factory.AddGameAsync(_genreId);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static ReviewRequest NewReview(int score = 9) =>
        new(score, "Puikus žaidimas", "Įtraukianti istorija ir gražus pasaulis.");

    private static string ReviewsPath(int genreId, int gameId) => $"/api/genres/{genreId}/games/{gameId}/reviews";

    private string ReviewsPath() => ReviewsPath(_genreId, _gameId);

    private async Task<ReviewResponse> CreateReviewAsync(ReviewRequest? request = null, HttpClient? client = null)
    {
        var response = await (client ?? _author).PostAsJsonAsync(ReviewsPath(), request ?? NewReview());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ReviewResponse>())!;
    }

    private async Task<PagedResponse<ReviewResponse>> ListAsync(string query = "") =>
        (await _guest.GetFromJsonAsync<PagedResponse<ReviewResponse>>($"{ReviewsPath()}{query}"))!;

    // --- Create ---

    [Fact]
    public async Task Member_writes_a_review_and_gets_201_with_its_location()
    {
        var response = await _author.PostAsJsonAsync(ReviewsPath(), NewReview(score: 8));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ReviewResponse>();
        Assert.Equal($"{ReviewsPath()}/{created!.Id}", response.Headers.Location?.OriginalString);

        var fetched = await _guest.GetFromJsonAsync<ReviewResponse>(response.Headers.Location);
        var me = await _author.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal(8, fetched!.Score);
        Assert.Equal("Puikus žaidimas", fetched.Title);
        Assert.Equal(_gameId, fetched.GameId);
        Assert.Equal(me!.UserName, fetched.Author);
    }

    [Fact]
    public async Task Writing_a_second_review_for_the_same_game_returns_409()
    {
        await CreateReviewAsync();

        var response = await _author.PostAsJsonAsync(ReviewsPath(), NewReview(score: 2));

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Create_for_a_game_under_a_different_genre_returns_404()
    {
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _author.PostAsJsonAsync(ReviewsPath(otherGenreId, _gameId), NewReview());

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_for_unknown_game_returns_404()
    {
        var response = await _author.PostAsJsonAsync(ReviewsPath(_genreId, 999999), NewReview());

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Create_with_score_outside_1_to_10_returns_422(int score)
    {
        var response = await _author.PostAsJsonAsync(ReviewsPath(), NewReview(score));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public async Task Create_accepts_the_edge_scores(int score)
    {
        var review = await CreateReviewAsync(NewReview(score));

        Assert.Equal(score, review.Score);
    }

    [Fact]
    public async Task Create_with_empty_title_returns_422()
    {
        var response = await _author.PostAsJsonAsync(ReviewsPath(), NewReview() with { Title = "" });

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_by_guest_returns_401()
    {
        var response = await _guest.PostAsJsonAsync(ReviewsPath(), NewReview());

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    // --- Get ---

    [Fact]
    public async Task Get_review_through_a_different_game_returns_404()
    {
        var review = await CreateReviewAsync();
        var otherGameId = await factory.AddGameAsync(_genreId);

        var response = await _guest.GetAsync($"{ReviewsPath(_genreId, otherGameId)}/{review.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_review_through_a_different_genre_returns_404()
    {
        var review = await CreateReviewAsync();
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _guest.GetAsync($"{ReviewsPath(otherGenreId, _gameId)}/{review.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Review_links_to_itself_and_its_game()
    {
        var review = await CreateReviewAsync();

        Assert.Contains(review.Links, l => l is { Rel: "self", Method: "GET" } && l.Href == $"{ReviewsPath()}/{review.Id}");
        Assert.Contains(review.Links, l => l is { Rel: "game", Method: "GET" } && l.Href == $"/api/genres/{_genreId}/games/{_gameId}");
    }

    public static TheoryData<UserRole?, bool> LinkViewers => new()
    {
        { null, false },             // guest
        { UserRole.Member, false },  // a member who did not write the review
        { UserRole.Admin, true },
    };

    [Theory]
    [MemberData(nameof(LinkViewers))]
    public async Task Update_and_delete_links_are_only_shown_to_the_author_and_admins(UserRole? viewerRole, bool expected)
    {
        var review = await CreateReviewAsync();
        var viewer = viewerRole is null ? _guest : await factory.CreateClientAsAsync(viewerRole.Value);

        var fetched = await viewer.GetFromJsonAsync<ReviewResponse>($"{ReviewsPath()}/{review.Id}");

        Assert.Equal(expected, fetched!.Links.Any(l => l is { Rel: "update", Method: "PUT" }));
        Assert.Equal(expected, fetched.Links.Any(l => l is { Rel: "delete", Method: "DELETE" }));
    }

    [Fact]
    public async Task Author_gets_update_and_delete_links()
    {
        var review = await CreateReviewAsync();

        Assert.Contains(review.Links, l => l.Rel == "update");
        Assert.Contains(review.Links, l => l.Rel == "delete");
    }

    // --- List ---

    [Fact]
    public async Task List_for_a_game_under_a_different_genre_returns_404()
    {
        var otherGenreId = await factory.AddGenreAsync();

        var response = await _guest.GetAsync(ReviewsPath(otherGenreId, _gameId));

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_contains_only_the_reviews_of_that_game_newest_first()
    {
        await factory.AddReviewsAsync(_gameId, 5, 7);
        await factory.AddReviewsAsync(await factory.AddGameAsync(_genreId), 1);

        var page = await ListAsync();

        Assert.Equal(new[] { 7, 5 }, page.Items.Select(r => r.Score));
    }

    [Fact]
    public async Task List_filters_by_score_range()
    {
        await factory.AddReviewsAsync(_gameId, 3, 6, 9);

        var page = await ListAsync("?minScore=5&maxScore=8");

        Assert.Equal(new[] { 6 }, page.Items.Select(r => r.Score));
    }

    [Fact]
    public async Task List_is_paged()
    {
        await factory.AddReviewsAsync(_gameId, 4, 5, 6);

        var page = await ListAsync("?pageSize=2");

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }

    // --- Update ---

    [Fact]
    public async Task Author_updates_the_review()
    {
        var review = await CreateReviewAsync(NewReview(score: 9));

        var response = await _author.PutAsJsonAsync($"{ReviewsPath()}/{review.Id}", new ReviewRequest(4, "Persigalvojau", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await _guest.GetFromJsonAsync<ReviewResponse>($"{ReviewsPath()}/{review.Id}");
        Assert.Equal(4, fetched!.Score);
        Assert.Equal("Persigalvojau", fetched.Title);
        Assert.Null(fetched.Body);
        Assert.NotNull(fetched.UpdatedAt);
    }

    [Fact]
    public async Task Another_member_cannot_update_the_review()
    {
        var review = await CreateReviewAsync();
        var stranger = await factory.CreateClientAsAsync(UserRole.Member);

        var response = await stranger.PutAsJsonAsync($"{ReviewsPath()}/{review.Id}", NewReview(score: 1));

        ProblemAssert.IsProblem(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_can_update_any_review()
    {
        var review = await CreateReviewAsync();
        var admin = await factory.CreateClientAsAsync(UserRole.Admin);

        var response = await admin.PutAsJsonAsync($"{ReviewsPath()}/{review.Id}", NewReview(score: 5));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_with_score_outside_1_to_10_returns_422()
    {
        var review = await CreateReviewAsync();

        var response = await _author.PutAsJsonAsync($"{ReviewsPath()}/{review.Id}", NewReview(score: 11));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Update_through_a_different_game_returns_404()
    {
        var review = await CreateReviewAsync();
        var otherGameId = await factory.AddGameAsync(_genreId);

        var response = await _author.PutAsJsonAsync($"{ReviewsPath(_genreId, otherGameId)}/{review.Id}", NewReview());

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    // --- Delete ---

    [Fact]
    public async Task Author_deletes_the_review()
    {
        var review = await CreateReviewAsync();

        var response = await _author.DeleteAsync($"{ReviewsPath()}/{review.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _guest.GetAsync($"{ReviewsPath()}/{review.Id}")).StatusCode);
    }

    [Fact]
    public async Task Another_member_cannot_delete_the_review()
    {
        var review = await CreateReviewAsync();
        var stranger = await factory.CreateClientAsAsync(UserRole.Member);

        var response = await stranger.DeleteAsync($"{ReviewsPath()}/{review.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_can_delete_any_review()
    {
        var review = await CreateReviewAsync();
        var admin = await factory.CreateClientAsAsync(UserRole.Admin);

        var response = await admin.DeleteAsync($"{ReviewsPath()}/{review.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Delete_through_a_different_game_returns_404()
    {
        var review = await CreateReviewAsync();
        var otherGameId = await factory.AddGameAsync(_genreId);

        var response = await _author.DeleteAsync($"{ReviewsPath(_genreId, otherGameId)}/{review.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }
}
