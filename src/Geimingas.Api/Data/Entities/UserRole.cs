namespace Geimingas.Api.Data.Entities;

// Guests are unauthenticated visitors, so they have no stored role.
public enum UserRole
{
    Member = 1,
    Admin = 2,
}
