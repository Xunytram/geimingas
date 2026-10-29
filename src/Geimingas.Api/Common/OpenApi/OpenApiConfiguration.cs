using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Geimingas.Api.Common.OpenApi;

/// <summary>
/// Adjusts the generated OpenAPI document (/openapi/v1.json): adds the JWT bearer scheme,
/// marks endpoints that need a token, and fills in example values.
/// </summary>
public static class OpenApiConfiguration
{
    public const string BearerSchemeName = "Bearer";

    public static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Geimingas API";
            document.Info.Description =
                "Žaidimų vertinimo puslapio REST API. Hierarchija: žanras → žaidimas → atsiliepimas. " +
                "Prisijunkite per `POST /api/auth/login` ir gautą `accessToken` naudokite kaip Bearer žetoną.";

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[BearerSchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Prieigos žetonas (JWT), gautas prisijungus.",
            };
            return Task.CompletedTask;
        });

        // Endpoints with RequireAuthorization(...) need the token.
        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(BearerSchemeName, context.Document)] = [],
                });
            }
            return Task.CompletedTask;
        });

        options.AddSchemaTransformer(OpenApiExamples.ApplyAsync);
    }
}
