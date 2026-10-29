namespace Geimingas.Api.Data.Entities;

public class User
{
    public const int UserNameMaxLength = 50;
    public const int EmailMaxLength = 256;

    public int Id { get; set; }
    public required string UserName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.Member;
    public DateTimeOffset CreatedAt { get; set; }

    public List<RefreshToken> RefreshTokens { get; set; } = [];
}
