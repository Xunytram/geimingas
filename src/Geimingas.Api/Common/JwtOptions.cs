using System.ComponentModel.DataAnnotations;

namespace Geimingas.Api.Common;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = "Geimingas";
    [Required] public string Audience { get; set; } = "Geimingas";

    // HMAC-SHA256 needs at least 256 bits of key material.
    [Required, MinLength(32)] public string SigningKey { get; set; } = "";

    [Range(1, 60)] public int AccessTokenMinutes { get; set; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; set; } = 7;
}
