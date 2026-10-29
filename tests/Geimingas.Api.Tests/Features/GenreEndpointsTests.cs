using System.Net;
using System.Net.Http.Json;
using System.Text;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts;
using Geimingas.Contracts.Genres;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class GenreEndpointsTests(ApiFactory factory) : IAsyncLifetime
{
    private readonly HttpClient _client = factory.CreateClient();
    private HttpClient _admin = null!;

    public async Task InitializeAsync() => _admin = await factory.CreateClientAsAsync(UserRole.Admin);

    public Task DisposeAsync() => Task.CompletedTask;

    private static string UniqueName(string prefix = "Žanras") => $"{prefix} {Guid.NewGuid():N}";

    private async Task<GenreResponse> CreateGenreAsync(string? name = null)
    {
        var response = await _admin.PostAsJsonAsync("/api/genres", new GenreRequest(name ?? UniqueName(), "Aprašymas"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GenreResponse>())!;
    }

    // --- Create ---

    [Fact]
    public async Task Create_returns_201_with_location_of_the_new_genre()
    {
        var name = UniqueName();

        var response = await _admin.PostAsJsonAsync("/api/genres", new GenreRequest(name, "Ėjimais grįsti žaidimai"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<GenreResponse>();
        Assert.Equal($"/api/genres/{created!.Id}", response.Headers.Location?.OriginalString);

        var fetched = await _client.GetFromJsonAsync<GenreResponse>(response.Headers.Location);
        Assert.Equal(name, fetched!.Name);
        Assert.Equal("Ėjimais grįsti žaidimai", fetched.Description);
    }

    [Fact]
    public async Task Create_with_empty_name_returns_422()
    {
        var response = await _admin.PostAsJsonAsync("/api/genres", new GenreRequest("", null));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_with_name_longer_than_100_chars_returns_422()
    {
        var response = await _admin.PostAsJsonAsync("/api/genres", new GenreRequest(new string('a', 101), null));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Create_with_malformed_json_returns_400()
    {
        var body = new StringContent("{\"name\": ", Encoding.UTF8, "application/json");

        var response = await _admin.PostAsync("/api/genres", body);

        ProblemAssert.IsProblem(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_with_existing_name_returns_409()
    {
        var existing = await CreateGenreAsync();

        var response = await _admin.PostAsJsonAsync("/api/genres", new GenreRequest(existing.Name, null));

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
    }

    // --- Get ---

    [Fact]
    public async Task Get_unknown_genre_returns_404()
    {
        var response = await _client.GetAsync("/api/genres/999999");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_with_non_numeric_id_returns_404()
    {
        var response = await _client.GetAsync("/api/genres/abc");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Genre_reports_how_many_games_it_has()
    {
        var genre = await CreateGenreAsync();
        await factory.AddGamesAsync(genre.Id, count: 2);

        var fetched = await _client.GetFromJsonAsync<GenreResponse>($"/api/genres/{genre.Id}");

        Assert.Equal(2, fetched!.GameCount);
    }

    [Fact]
    public async Task Genre_links_to_itself_and_its_games()
    {
        var genre = await CreateGenreAsync();

        Assert.Contains(genre.Links, l => l is { Rel: "self", Method: "GET" } && l.Href == $"/api/genres/{genre.Id}");
        Assert.Contains(genre.Links, l => l is { Rel: "games", Method: "GET" } && l.Href == $"/api/genres/{genre.Id}/games");
    }

    [Fact]
    public async Task Admin_gets_update_and_delete_links()
    {
        var genre = await CreateGenreAsync();

        var fetched = await _admin.GetFromJsonAsync<GenreResponse>($"/api/genres/{genre.Id}");

        Assert.Contains(fetched!.Links, l => l is { Rel: "update", Method: "PUT" });
        Assert.Contains(fetched.Links, l => l is { Rel: "delete", Method: "DELETE" });
    }

    [Theory]
    [InlineData(null)]
    [InlineData(UserRole.Member)]
    public async Task Guests_and_members_get_no_update_or_delete_links(UserRole? role)
    {
        var genre = await CreateGenreAsync();
        var client = role is null ? _client : await factory.CreateClientAsAsync(role.Value);

        var fetched = await client.GetFromJsonAsync<GenreResponse>($"/api/genres/{genre.Id}");

        Assert.DoesNotContain(fetched!.Links, l => l.Rel is "update" or "delete");
    }

    // --- Authorization ---

    public static TheoryData<string, string> WriteRequests => new()
    {
        { "POST", "/api/genres" },
        { "PUT", "/api/genres/1" },
        { "DELETE", "/api/genres/1" },
    };

    private static HttpRequestMessage WriteRequest(string method, string path) =>
        new(new HttpMethod(method), path) { Content = JsonContent.Create(new GenreRequest(UniqueName(), null)) };

    [Theory]
    [MemberData(nameof(WriteRequests))]
    public async Task Writes_by_guests_return_401(string method, string path)
    {
        var response = await _client.SendAsync(WriteRequest(method, path));

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(WriteRequests))]
    public async Task Writes_by_members_return_403(string method, string path)
    {
        var member = await factory.CreateClientAsAsync(UserRole.Member);

        var response = await member.SendAsync(WriteRequest(method, path));

        ProblemAssert.IsProblem(response, HttpStatusCode.Forbidden);
    }

    // --- Update ---

    [Fact]
    public async Task Update_replaces_name_and_description()
    {
        var genre = await CreateGenreAsync();
        var newName = UniqueName("Pervadintas");

        var response = await _admin.PutAsJsonAsync($"/api/genres/{genre.Id}", new GenreRequest(newName, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<GenreResponse>($"/api/genres/{genre.Id}");
        Assert.Equal(newName, fetched!.Name);
        Assert.Null(fetched.Description);
    }

    [Fact]
    public async Task Update_unknown_genre_returns_404()
    {
        var response = await _admin.PutAsJsonAsync("/api/genres/999999", new GenreRequest(UniqueName(), null));

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_with_blank_name_returns_422()
    {
        var genre = await CreateGenreAsync();

        var response = await _admin.PutAsJsonAsync($"/api/genres/{genre.Id}", new GenreRequest(" ", null));

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Update_to_another_genres_name_returns_409()
    {
        var first = await CreateGenreAsync();
        var second = await CreateGenreAsync();

        var response = await _admin.PutAsJsonAsync($"/api/genres/{second.Id}", new GenreRequest(first.Name, null));

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
    }

    // --- Delete ---

    [Fact]
    public async Task Delete_returns_204_and_the_genre_is_gone()
    {
        var genre = await CreateGenreAsync();

        var response = await _admin.DeleteAsync($"/api/genres/{genre.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/genres/{genre.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_unknown_genre_returns_404()
    {
        var response = await _admin.DeleteAsync("/api/genres/999999");

        ProblemAssert.IsProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_genre_that_has_games_returns_409_and_keeps_it()
    {
        var genre = await CreateGenreAsync();
        await factory.AddGamesAsync(genre.Id, count: 1);

        var response = await _admin.DeleteAsync($"/api/genres/{genre.Id}");

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/genres/{genre.Id}")).StatusCode);
    }

    // --- List ---

    [Fact]
    public async Task List_filters_by_name_case_insensitively_and_pages_in_name_order()
    {
        var prefix = UniqueName("Puslapiai");
        foreach (var suffix in new[] { "C", "A", "B" })
        {
            await CreateGenreAsync($"{prefix} {suffix}");
        }

        var search = Uri.EscapeDataString(prefix.ToLowerInvariant());
        var page1 = await _client.GetFromJsonAsync<PagedResponse<GenreResponse>>($"/api/genres?search={search}&pageSize=2");

        Assert.Equal(3, page1!.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(new[] { $"{prefix} A", $"{prefix} B" }, page1.Items.Select(g => g.Name));

        var next = Assert.Single(page1.Links, l => l.Rel == "next");
        var page2 = await _client.GetFromJsonAsync<PagedResponse<GenreResponse>>(next.Href);

        Assert.Equal(new[] { $"{prefix} C" }, page2!.Items.Select(g => g.Name));
        Assert.DoesNotContain(page2.Links, l => l.Rel == "next");
        Assert.Contains(page2.Links, l => l.Rel == "prev");
    }
}
