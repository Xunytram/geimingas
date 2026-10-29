using System.Net.Http.Headers;
using System.Net.Http.Json;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Features.Auth;
using Geimingas.Contracts.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Geimingas.Api.Tests.Infrastructure;

public static class TestUsers
{
    public const string Password = "Slaptazodis123!";

    /// <summary>Inserts a user with <see cref="Password"/> directly into the database and returns the user name.</summary>
    public static async Task<string> CreateUserAsync(this ApiFactory factory, UserRole role)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var id = Guid.NewGuid().ToString("N");
        var user = new User
        {
            UserName = $"{role.ToString().ToLowerInvariant()}-{id[..12]}",
            Email = $"{id}@test.lt",
            PasswordHash = "",
            Role = role,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        user.PasswordHash = hasher.HashPassword(user, Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.UserName;
    }

    /// <summary>Moves a refresh token's expiry into the past.</summary>
    public static async Task ExpireRefreshTokenAsync(this ApiFactory factory, string rawToken)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = TokenService.Hash(rawToken);

        var token = await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        token.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    /// <summary>Creates a user with the given role, logs in, and returns a client that sends its access token.</summary>
    public static async Task<HttpClient> CreateClientAsAsync(this ApiFactory factory, UserRole role)
    {
        var userName = await factory.CreateUserAsync(role);
        var client = factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(userName, Password));
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }
}
