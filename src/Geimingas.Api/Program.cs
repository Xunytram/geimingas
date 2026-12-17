using FluentValidation;
using Geimingas.Api.Common;
using Geimingas.Api.Common.OpenApi;
using Geimingas.Api.Data;
using Geimingas.Api.Data.Entities;
using Geimingas.Api.Data.Seed;
using Geimingas.Api.Features.Auth;
using Geimingas.Api.Features.Dashboard;
using Geimingas.Api.Features.Games;
using Geimingas.Api.Features.Genres;
using Geimingas.Api.Features.Reviews;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.GetSigningKey(),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Member, policy => policy.RequireRole(nameof(UserRole.Member), nameof(UserRole.Admin)))
    .AddPolicy(Policies.Admin, policy => policy.RequireRole(nameof(UserRole.Admin)));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<TokenService>();

builder.Services.AddOptions<SeedOptions>()
    .Bind(builder.Configuration.GetSection(SeedOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddScoped<DatabaseSeeder>();

// Errors are returned as RFC 9457 problem details (application/problem+json).
builder.Services.AddProblemDetails();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddOpenApi(OpenApiConfiguration.Configure);
builder.Services.AddHealthChecks();

var app = builder.Build();

// Single-instance course project: apply pending migrations (and optionally demo data) on startup.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

    if (scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value.Enabled)
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}

// Exceptions become problem details. Known client errors keep their 4xx code instead of 500:
// malformed JSON or bad parameters (400) and DB unique/foreign-key violations from concurrent requests (409).
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception => exception switch
    {
        BadHttpRequestException badRequest => badRequest.StatusCode,
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation } }
            => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError,
    },
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.MapStaticAssets();

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapOpenApi("/openapi/{documentName}.yaml"); // same document as YAML (docs/api-spec.yaml)
app.MapScalarApiReference();
app.MapHealthChecks("/health");

// Feature endpoints are mapped onto this group (see Features/).
var api = app.MapGroup("/api");
api.MapAuthEndpoints();
api.MapGenreEndpoints();
api.MapGameEndpoints();
api.MapReviewEndpoints();
api.MapDashboardEndpoints();

// Any other path that is not under /api is a client-side Blazor route.
// /api paths are excluded, so routing answers them itself: unknown path 404, wrong method 405,
// wrong Content-Type 415 (UseStatusCodePages turns these into problem details).
app.MapFallbackToFile("{*path:nonfile:regex(^(?!api(/|$)))}", "index.html");
app.MapFallbackToFile("/", "index.html"); // the catch-all above does not match an empty path

app.Run();
