using System.Text.Json;
using Geimingas.Contracts;
using Geimingas.Contracts.Auth;
using Geimingas.Contracts.Games;
using Geimingas.Contracts.Genres;
using Geimingas.Contracts.Reviews;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Geimingas.Api.Common.OpenApi;

/// <summary>Example values shown in the OpenAPI document for requests and responses.</summary>
public static class OpenApiExamples
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset Created = new(2026, 9, 14, 18, 30, 0, TimeSpan.Zero);

    private static readonly Dictionary<Type, object> Examples = new()
    {
        [typeof(RegisterRequest)] = new RegisterRequest("zaidejas", "zaidejas@geimingas.lt", "Slaptazodis123!"),
        [typeof(LoginRequest)] = new LoginRequest("tomas", "Geimingas123!"),
        [typeof(UserResponse)] = new UserResponse(2, "tomas", "tomas@geimingas.lt", "Member"),
        [typeof(AuthResponse)] = new AuthResponse(
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIyIiwibmFtZSI6InRvbWFzIiwicm9sZSI6Ik1lbWJlciJ9.…",
            Created.AddMinutes(15),
            new UserResponse(2, "tomas", "tomas@geimingas.lt", "Member")),

        [typeof(GenreRequest)] = new GenreRequest("Strategijos", "Planavimas, išteklių valdymas ir taktiniai sprendimai."),
        [typeof(GenreResponse)] = new GenreResponse(
            2, "Strategijos", "Planavimas, išteklių valdymas ir taktiniai sprendimai.", 4, Created,
            [
                new Link("self", "/api/genres/2", "GET"),
                new Link("games", "/api/genres/2/games", "GET"),
                new Link("update", "/api/genres/2", "PUT"),
                new Link("delete", "/api/genres/2", "DELETE"),
            ]),

        [typeof(GameRequest)] = new GameRequest(
            "Civilization VI", "Ėjimais grįsta strategija nuo akmens amžiaus iki kosmoso eros.", "Firaxis Games",
            new DateOnly(2016, 10, 21), "https://cdn.cloudflare.steamstatic.com/steam/apps/289070/header.jpg"),
        [typeof(GameResponse)] = new GameResponse(
            5, 2, "Civilization VI", "Ėjimais grįsta strategija nuo akmens amžiaus iki kosmoso eros.", "Firaxis Games",
            new DateOnly(2016, 10, 21), "https://cdn.cloudflare.steamstatic.com/steam/apps/289070/header.jpg",
            7.5, 2, 2, "tomas", Created, null,
            [
                new Link("self", "/api/genres/2/games/5", "GET"),
                new Link("genre", "/api/genres/2", "GET"),
                new Link("reviews", "/api/genres/2/games/5/reviews", "GET"),
            ]),

        [typeof(ReviewRequest)] = new ReviewRequest(8, "Dar vienas ėjimas...", "Lengva prarasti laiko nuovoką."),
        [typeof(ReviewResponse)] = new ReviewResponse(
            12, 5, 8, "Dar vienas ėjimas...", "Lengva prarasti laiko nuovoką.", 2, "tomas", Created, null,
            [
                new Link("self", "/api/genres/2/games/5/reviews/12", "GET"),
                new Link("game", "/api/genres/2/games/5", "GET"),
            ]),
    };

    public static Task ApplyAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken ct)
    {
        if (Examples.TryGetValue(context.JsonTypeInfo.Type, out var example))
        {
            schema.Examples = [JsonSerializer.SerializeToNode(example, example.GetType(), Json)!];
        }
        return Task.CompletedTask;
    }
}
