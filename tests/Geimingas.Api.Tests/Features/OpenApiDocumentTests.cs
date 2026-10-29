using System.Text.Json;
using Geimingas.Api.Tests.Infrastructure;

namespace Geimingas.Api.Tests.Features;

/// <summary>The OpenAPI document is a graded deliverable, so its key parts are checked here.</summary>
[Collection(nameof(ApiCollection))]
public class OpenApiDocumentTests(ApiFactory factory) : IAsyncLifetime
{
    private JsonElement _document;

    public async Task InitializeAsync()
    {
        var json = await factory.CreateClient().GetStringAsync("/openapi/v1.json");
        _document = JsonDocument.Parse(json).RootElement;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private JsonElement Operation(string method, string path) =>
        _document.GetProperty("paths").GetProperty(path).GetProperty(method.ToLowerInvariant());

    private IEnumerable<string> ResponseCodes(string method, string path) =>
        Operation(method, path).GetProperty("responses").EnumerateObject().Select(r => r.Name);

    private const string Genres = "/api/genres";
    private const string Genre = "/api/genres/{genreId}";
    private const string Games = "/api/genres/{genreId}/games";
    private const string Game = "/api/genres/{genreId}/games/{gameId}";
    private const string Reviews = "/api/genres/{genreId}/games/{gameId}/reviews";
    private const string Review = "/api/genres/{genreId}/games/{gameId}/reviews/{reviewId}";

    [Fact]
    public void Document_declares_a_bearer_jwt_security_scheme()
    {
        var schemes = _document.GetProperty("components").GetProperty("securitySchemes");
        var bearer = schemes.EnumerateObject().Single().Value;

        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());
    }

    [Theory]
    [InlineData("POST", Genres, true)]
    [InlineData("DELETE", Review, true)]
    [InlineData("GET", "/api/auth/me", true)]
    [InlineData("GET", Genres, false)]
    [InlineData("GET", Game, false)]
    [InlineData("POST", "/api/auth/login", false)]
    public void Only_endpoints_that_need_login_require_the_token(string method, string path, bool needsLogin)
    {
        var operation = Operation(method, path);

        Assert.Equal(needsLogin, operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0);
        if (needsLogin)
        {
            Assert.Contains("401", ResponseCodes(method, path));
        }
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/refresh")]
    public void Login_and_refresh_document_401_for_bad_credentials_or_sessions(string path)
    {
        Assert.Contains("401", ResponseCodes("POST", path));
    }

    [Theory]
    [InlineData("POST", Genres)]
    [InlineData("PUT", Game)]
    [InlineData("POST", Reviews)]
    [InlineData("POST", "/api/auth/register")]
    public void Endpoints_with_a_json_body_document_400(string method, string path)
    {
        Assert.Contains("400", ResponseCodes(method, path));
    }

    [Theory]
    [InlineData("POST", Genres)]
    [InlineData("PUT", Genre)]
    [InlineData("DELETE", Genre)]
    [InlineData("PUT", Game)]
    [InlineData("DELETE", Game)]
    [InlineData("PUT", Review)]
    [InlineData("DELETE", Review)]
    public void Endpoints_that_check_role_or_ownership_document_403(string method, string path)
    {
        Assert.Contains("403", ResponseCodes(method, path));
    }

    [Theory]
    [InlineData("POST", Genres)]
    [InlineData("PUT", Genre)]
    [InlineData("DELETE", Genre)]
    [InlineData("POST", Reviews)]
    [InlineData("POST", "/api/auth/register")]
    public void Endpoints_that_can_conflict_document_409(string method, string path)
    {
        Assert.Contains("409", ResponseCodes(method, path));
    }

    [Theory]
    [InlineData("GenreRequest")]
    [InlineData("GameRequest")]
    [InlineData("ReviewRequest")]
    [InlineData("RegisterRequest")]
    [InlineData("LoginRequest")]
    [InlineData("GenreResponse")]
    [InlineData("GameResponse")]
    [InlineData("ReviewResponse")]
    public void Request_and_response_schemas_include_an_example(string schemaName)
    {
        var schema = _document.GetProperty("components").GetProperty("schemas").GetProperty(schemaName);

        Assert.True(schema.TryGetProperty("example", out _) || schema.TryGetProperty("examples", out _));
    }
}
