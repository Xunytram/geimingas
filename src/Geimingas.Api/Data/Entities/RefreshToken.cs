namespace Geimingas.Api.Data.Entities;

/// <summary>
/// A refresh token is single-use: refreshing revokes it and issues a new one in the same family.
/// Presenting an already-revoked token means it was stolen, so the whole family gets revoked.
/// Only a hash of the token is stored.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public required string TokenHash { get; set; }
    public Guid FamilyId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
