using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Tests.Infrastructure;
using Geimingas.Contracts.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Geimingas.Api.Tests.Features;

[Collection(nameof(ApiCollection))]
public class AuthEndpointsTests(ApiFactory factory)
{
    private const string RefreshCookieName = "geimingas_refresh";

    // Cookies are handled by hand so tests can replay old refresh tokens.
    private readonly HttpClient _client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static RegisterRequest NewRegistration()
    {
        var id = Guid.NewGuid().ToString("N");
        return new RegisterRequest($"zaidejas-{id[..12]}", $"{id}@test.lt", TestUsers.Password);
    }

    private static string SetCookieHeader(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith($"{RefreshCookieName}="));

    /// <summary>The "name=value" part of the refresh cookie, ready to send back in a Cookie header.</summary>
    private static string RefreshCookie(HttpResponseMessage response) => SetCookieHeader(response).Split(';')[0];

    private async Task<HttpResponseMessage> LoginAsync(string userName, string password = TestUsers.Password) =>
        await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, password));

    private async Task<HttpResponseMessage> PostWithCookieAsync(string path, string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }
        return await _client.SendAsync(request);
    }

    // --- Register ---

    [Fact]
    public async Task Register_returns_201_with_a_member_and_an_access_token()
    {
        var registration = NewRegistration();

        var response = await _client.PostAsJsonAsync("/api/auth/register", registration);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(registration.UserName, auth!.User.UserName);
        Assert.Equal("Member", auth.User.Role);
        Assert.False(string.IsNullOrEmpty(auth.AccessToken));
    }

    [Fact]
    public async Task Register_with_taken_user_name_returns_409()
    {
        var first = NewRegistration();
        await _client.PostAsJsonAsync("/api/auth/register", first);

        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration() with { UserName = first.UserName });

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_with_taken_email_returns_409()
    {
        var first = NewRegistration();
        await _client.PostAsJsonAsync("/api/auth/register", first);

        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration() with { Email = first.Email });

        ProblemAssert.IsProblem(response, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_with_short_password_returns_422()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration() with { Password = "trumpas" });

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Register_with_invalid_email_returns_422()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", NewRegistration() with { Email = "ne-el-pastas" });

        ProblemAssert.IsProblem(response, HttpStatusCode.UnprocessableEntity);
    }

    // --- Login ---

    [Fact]
    public async Task Login_returns_a_token_carrying_the_user_id_and_role()
    {
        var userName = await factory.CreateUserAsync(UserRole.Admin);

        var response = await LoginAsync(userName);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        var token = new JsonWebTokenHandler().ReadJsonWebToken(auth!.AccessToken);
        Assert.Equal(auth.User.Id.ToString(), token.Subject);
        Assert.Equal("Admin", token.GetClaim("role").Value);
    }

    [Fact]
    public async Task Login_sets_the_refresh_cookie_as_http_only_secure_and_same_site_strict()
    {
        var userName = await factory.CreateUserAsync(UserRole.Member);

        var cookie = SetCookieHeader(await LoginAsync(userName)).ToLowerInvariant();

        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var userName = await factory.CreateUserAsync(UserRole.Member);

        var response = await LoginAsync(userName, "NeteisingasSlaptazodis1");

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_with_unknown_user_returns_401()
    {
        var response = await LoginAsync("nera-tokio-naudotojo");

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    // --- Me ---

    [Fact]
    public async Task Me_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_returns_the_logged_in_user()
    {
        var userName = await factory.CreateUserAsync(UserRole.Member);
        var auth = await (await LoginAsync(userName)).Content.ReadFromJsonAsync<AuthResponse>();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var me = await (await _client.SendAsync(request)).Content.ReadFromJsonAsync<UserResponse>();

        Assert.Equal(userName, me!.UserName);
    }

    // --- Refresh ---

    [Fact]
    public async Task Refresh_returns_a_new_access_token_and_rotates_the_cookie()
    {
        var login = await LoginAsync(await factory.CreateUserAsync(UserRole.Member));
        var oldCookie = RefreshCookie(login);

        var response = await PostWithCookieAsync("/api/auth/refresh", oldCookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrEmpty(auth!.AccessToken));
        Assert.NotEqual(oldCookie, RefreshCookie(response));
    }

    [Fact]
    public async Task Refresh_with_an_expired_token_returns_401()
    {
        var login = await LoginAsync(await factory.CreateUserAsync(UserRole.Member));
        var cookie = RefreshCookie(login);
        await factory.ExpireRefreshTokenAsync(cookie.Split('=', 2)[1]);

        var response = await PostWithCookieAsync("/api/auth/refresh", cookie);

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_without_cookie_returns_401()
    {
        var response = await PostWithCookieAsync("/api/auth/refresh", cookie: null);

        ProblemAssert.IsProblem(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reusing_a_rotated_refresh_token_returns_401_and_ends_the_whole_session()
    {
        var login = await LoginAsync(await factory.CreateUserAsync(UserRole.Member));
        var firstCookie = RefreshCookie(login);
        var secondCookie = RefreshCookie(await PostWithCookieAsync("/api/auth/refresh", firstCookie));

        var replay = await PostWithCookieAsync("/api/auth/refresh", firstCookie);

        ProblemAssert.IsProblem(replay, HttpStatusCode.Unauthorized);
        var afterReplay = await PostWithCookieAsync("/api/auth/refresh", secondCookie);
        ProblemAssert.IsProblem(afterReplay, HttpStatusCode.Unauthorized);
    }

    // --- Logout ---

    [Fact]
    public async Task Logout_returns_204_and_the_refresh_token_stops_working()
    {
        var login = await LoginAsync(await factory.CreateUserAsync(UserRole.Member));
        var cookie = RefreshCookie(login);

        var logout = await PostWithCookieAsync("/api/auth/logout", cookie);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        ProblemAssert.IsProblem(await PostWithCookieAsync("/api/auth/refresh", cookie), HttpStatusCode.Unauthorized);
    }
}
