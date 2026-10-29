namespace Geimingas.Contracts.Auth;

/// <summary>Returned by register, login and refresh. The refresh token is sent separately as an HttpOnly cookie.</summary>
public record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, UserResponse User);
