namespace Geimingas.Api.Features.Auth;

/// <summary>
/// The refresh token travels only in this cookie:
/// HttpOnly (JavaScript cannot read it), Secure (HTTPS only), SameSite=Strict (not sent
/// from other sites), and scoped to /api/auth so ordinary API calls never carry it.
/// </summary>
public static class RefreshCookie
{
    public const string Name = "geimingas_refresh";
    private const string Path = "/api/auth";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Set(HttpResponse response, IssuedToken token) =>
        response.Cookies.Append(Name, token.Value, Options(token.ExpiresAt));

    public static void Clear(HttpResponse response) => response.Cookies.Delete(Name, Options(expires: null));

    private static CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
    };
}
