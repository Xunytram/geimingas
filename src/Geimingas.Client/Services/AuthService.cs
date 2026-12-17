using System.Net.Http.Json;
using Geimingas.Contracts.Auth;

namespace Geimingas.Client.Services;

/// <summary>
/// Holds who is logged in. The access token (JWT, 15 min) lives only in memory, never in
/// localStorage, so injected scripts cannot steal it. The refresh token (7 days) is an
/// HttpOnly cookie the browser sends to /api/auth by itself; this class never sees it.
/// </summary>
public sealed class AuthService(HttpClient http)
{
    private Task<bool>? _refreshing;

    public string? AccessToken { get; private set; }
    public UserResponse? User { get; private set; }

    public bool IsLoggedIn => User is not null;
    public bool IsAdmin => User?.Role == "Admin";

    /// <summary>Raised on login, logout and when a refresh fails, so the header can redraw.</summary>
    public event Action? Changed;

    public Task LoginAsync(LoginRequest request) => SignInAsync("api/auth/login", request);

    public Task RegisterAsync(RegisterRequest request) => SignInAsync("api/auth/register", request);

    public async Task LogoutAsync()
    {
        try
        {
            // The server revokes the refresh token family and deletes the cookie.
            using var _ = await http.PostAsync("api/auth/logout", null);
        }
        catch (HttpRequestException)
        {
            // Offline: still forget the user locally.
        }
        SetSession(null);
    }

    /// <summary>
    /// Exchanges the refresh cookie for a new access token (the server rotates the cookie too).
    /// Called on app start, to restore the session after a page reload, and after a 401.
    /// </summary>
    public async Task<bool> RefreshAsync()
    {
        // Concurrent callers share one request: sending the same cookie twice would look like
        // token theft to the server, which then revokes the whole session.
        _refreshing ??= RefreshCoreAsync();
        try
        {
            return await _refreshing;
        }
        finally
        {
            _refreshing = null;
        }
    }

    private async Task<bool> RefreshCoreAsync()
    {
        try
        {
            using var response = await http.PostAsync("api/auth/refresh", null);
            SetSession(response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AuthResponse>() : null);
        }
        catch (HttpRequestException)
        {
            SetSession(null);
        }
        return IsLoggedIn;
    }

    private async Task SignInAsync<T>(string url, T request)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(url, request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(0, "Nepavyko susisiekti su serveriu. Patikrinkite interneto ryšį.");
        }

        using (response)
        {
            await Api.EnsureSuccessAsync(response);
            SetSession(await response.Content.ReadFromJsonAsync<AuthResponse>());
        }
    }

    private void SetSession(AuthResponse? session)
    {
        var wasLoggedIn = IsLoggedIn;
        AccessToken = session?.AccessToken;
        User = session?.User;
        if (wasLoggedIn || IsLoggedIn)
        {
            Changed?.Invoke();
        }
    }
}
