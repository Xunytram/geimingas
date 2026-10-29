using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Geimingas.Api.Common;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Geimingas.Api.Features.Auth;

public record IssuedToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Creates access tokens (JWT) and refresh tokens (random strings, stored hashed).</summary>
public class TokenService(IOptions<JwtOptions> options, AppDbContext db, TimeProvider time)
{
    private readonly JwtOptions _jwt = options.Value;

    /// <summary>
    /// A short-lived JWT signed with HMAC-SHA256. It carries the user ID (sub), user name (name)
    /// and role (role), so the API can authorize requests without a database lookup.
    /// </summary>
    public IssuedToken CreateAccessToken(User user)
    {
        var now = time.GetUtcNow();
        var expiresAt = now.AddMinutes(_jwt.AccessTokenMinutes);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
                ["name"] = user.UserName,
                ["role"] = user.Role.ToString(),
            },
            SigningCredentials = new SigningCredentials(_jwt.GetSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new IssuedToken(token, expiresAt);
    }

    /// <summary>
    /// Adds a new refresh token in the given family to the context (the caller saves) and
    /// returns its raw value for the cookie. Only the SHA-256 hash is stored.
    /// </summary>
    public IssuedToken AddRefreshToken(User user, Guid familyId)
    {
        var now = time.GetUtcNow();
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var expiresAt = now.AddDays(_jwt.RefreshTokenDays);

        db.RefreshTokens.Add(new RefreshToken
        {
            User = user,
            TokenHash = Hash(value),
            FamilyId = familyId,
            CreatedAt = now,
            ExpiresAt = expiresAt,
        });

        return new IssuedToken(value, expiresAt);
    }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
