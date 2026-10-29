using System.Security.Claims;
using Geimingas.Api.Common;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Contracts.Auth;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Autentifikacija");

        auth.MapPost("/register", Register)
            .WithValidation<RegisterRequest>()
            .WithSummary("Registracija")
            .WithDescription("Sukuria naujo nario paskyrą ir iš karto prijungia: grąžina prieigos žetoną ir nustato atnaujinimo žetono slapuką.");

        auth.MapPost("/login", Login)
            .WithValidation<LoginRequest>()
            .WithSummary("Prisijungimas")
            .WithDescription("Grąžina prieigos žetoną (JWT) ir nustato HttpOnly atnaujinimo žetono slapuką.");

        auth.MapPost("/refresh", Refresh)
            .WithSummary("Atnaujinti žetonus")
            .WithDescription("Pagal atnaujinimo žetono slapuką išduoda naują prieigos žetoną ir naują atnaujinimo žetoną (rotacija). Pakartotinai panaudojus seną žetoną, atšaukiama visa sesija.");

        auth.MapPost("/logout", Logout)
            .WithSummary("Atsijungimas")
            .WithDescription("Atšaukia sesijos atnaujinimo žetonus ir ištrina slapuką.");

        auth.MapGet("/me", Me)
            .RequireAuthorization()
            .WithSummary("Prisijungęs naudotojas");
    }

    private static async Task<Results<Created<AuthResponse>, ProblemHttpResult>> Register(
        RegisterRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenService tokens,
        TimeProvider time, HttpResponse response, CancellationToken ct)
    {
        var userName = request.UserName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.UserName == userName, ct))
        {
            return Conflict("Toks naudotojo vardas jau užimtas.");
        }
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return Conflict("Šis el. pašto adresas jau naudojamas.");
        }

        var user = new User
        {
            UserName = userName,
            Email = email,
            PasswordHash = "",
            Role = UserRole.Member,
            CreatedAt = time.GetUtcNow(),
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        var body = await SignInAsync(user, familyId: Guid.NewGuid(), db, tokens, response, ct);
        return TypedResults.Created("/api/auth/me", body);
    }

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> Login(
        LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, TokenService tokens,
        HttpResponse response, CancellationToken ct)
    {
        var userName = request.UserName.Trim();
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserName == userName, ct);

        var check = user is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (check == PasswordVerificationResult.Failed)
        {
            return Unauthorized("Neteisingas naudotojo vardas arba slaptažodis.");
        }
        if (check == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user!.PasswordHash = hasher.HashPassword(user, request.Password);
        }

        return TypedResults.Ok(await SignInAsync(user!, familyId: Guid.NewGuid(), db, tokens, response, ct));
    }

    private static async Task<Results<Ok<AuthResponse>, ProblemHttpResult>> Refresh(
        HttpRequest request, HttpResponse response, AppDbContext db, TokenService tokens, TimeProvider time, CancellationToken ct)
    {
        var value = RefreshCookie.Read(request);
        if (value is null)
        {
            return EndSession(response);
        }

        var hash = TokenService.Hash(value);
        var token = await db.RefreshTokens.Include(t => t.User).FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null)
        {
            return EndSession(response);
        }

        var now = time.GetUtcNow();
        if (token.RevokedAt is not null)
        {
            // An already-used token came back: someone else may have a copy. Revoke the whole session.
            await RevokeFamilyAsync(db, token.FamilyId, now, ct);
            return EndSession(response);
        }
        if (token.ExpiresAt <= now)
        {
            return EndSession(response);
        }

        token.RevokedAt = now;
        return TypedResults.Ok(await SignInAsync(token.User, token.FamilyId, db, tokens, response, ct));
    }

    private static async Task<NoContent> Logout(
        HttpRequest request, HttpResponse response, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var value = RefreshCookie.Read(request);
        if (value is not null)
        {
            var hash = TokenService.Hash(value);
            var familyId = await db.RefreshTokens
                .Where(t => t.TokenHash == hash)
                .Select(t => (Guid?)t.FamilyId)
                .FirstOrDefaultAsync(ct);
            if (familyId is not null)
            {
                await RevokeFamilyAsync(db, familyId.Value, time.GetUtcNow(), ct);
            }
        }

        RefreshCookie.Clear(response);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<UserResponse>, NotFound>> Me(ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([principal.GetUserId()], ct);
        return user is null ? TypedResults.NotFound() : TypedResults.Ok(ToResponse(user));
    }

    /// <summary>Saves pending changes, issues both tokens and sets the refresh cookie.</summary>
    private static async Task<AuthResponse> SignInAsync(
        User user, Guid familyId, AppDbContext db, TokenService tokens, HttpResponse response, CancellationToken ct)
    {
        var refreshToken = tokens.AddRefreshToken(user, familyId);
        await db.SaveChangesAsync(ct);

        // Created after saving so a newly registered user already has an ID for the "sub" claim.
        var accessToken = tokens.CreateAccessToken(user);
        RefreshCookie.Set(response, refreshToken);
        return new AuthResponse(accessToken.Value, accessToken.ExpiresAt, ToResponse(user));
    }

    private static Task RevokeFamilyAsync(AppDbContext db, Guid familyId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

    private static ProblemHttpResult EndSession(HttpResponse response)
    {
        RefreshCookie.Clear(response);
        return Unauthorized("Sesija nebegalioja. Prisijunkite iš naujo.");
    }

    private static UserResponse ToResponse(User user) => new(user.Id, user.UserName, user.Email, user.Role.ToString());

    private static ProblemHttpResult Conflict(string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, detail: detail);

    private static ProblemHttpResult Unauthorized(string detail) =>
        TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, detail: detail);
}
