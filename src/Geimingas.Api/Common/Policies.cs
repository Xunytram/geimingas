using System.Security.Claims;
using Geimingas.Api.Data.Entities;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Geimingas.Api.Common;

/// <summary>Authorization policy names. Guests are simply unauthenticated requests.</summary>
public static class Policies
{
    /// <summary>Any logged-in user (Member or Admin).</summary>
    public const string Member = nameof(Member);

    public const string Admin = nameof(Admin);
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>The user ID from the access token's "sub" claim. Only call on authenticated requests.</summary>
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole(nameof(UserRole.Admin));

    /// <summary>Admins may change anything; members only what they created.</summary>
    public static bool CanModify(this ClaimsPrincipal user, int ownerId) =>
        user.Identity?.IsAuthenticated == true && (user.IsAdmin() || user.GetUserId() == ownerId);
}

public static class EndpointAuthorizationExtensions
{
    /// <summary>Requires a valid access token (and optionally a policy) and documents the 401 response.</summary>
    public static RouteHandlerBuilder RequireLogin(this RouteHandlerBuilder builder, string? policy = null) =>
        (policy is null ? builder.RequireAuthorization() : builder.RequireAuthorization(policy))
            .ProducesProblem(StatusCodes.Status401Unauthorized);
}
