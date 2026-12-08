using Kpz.Lab3.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Kpz.Lab3.Api.OpenApi;

/// <summary>
/// Додає до документа OpenAPI загальні відомості та схему безпеки OAuth 2.0
/// (Authorization Code + PKCE через Keycloak), а до захищених операцій — вимогу цієї схеми.
/// Завдяки цьому Scalar показує кнопку входу й надсилає маркер у заголовку Authorization.
/// </summary>
public static class OAuthSecurityTransformers
{
    public const string SchemeName = "keycloak";

    public static OpenApiOptions AddKeycloakSecurity(this OpenApiOptions options, OidcOptions oidc)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info = new OpenApiInfo
            {
                Title = "Field Service CRM API",
                Version = "v1",
                Description = "Web API CRM для виїзного сервісу (варіант 27): клієнти, адреси, майстри, "
                    + "склад матеріалів і заявки на виїзд. Автентифікація — Keycloak (OpenID Connect).",
                License = new OpenApiLicense { Name = "MIT" },
            };

            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Вхід через Keycloak (Authorization Code + PKCE).",
                Flows = new OpenApiOAuthFlows
                {
                    AuthorizationCode = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri($"{oidc.Authority}/protocol/openid-connect/auth"),
                        TokenUrl = new Uri($"{oidc.Authority}/protocol/openid-connect/token"),
                        Scopes = new Dictionary<string, string> { ["openid"] = "Ідентифікація користувача" },
                    },
                },
            };
            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, _) =>
        {
            var metadata = context.Description.ActionDescriptor.EndpointMetadata;
            if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(SchemeName, context.Document)] = ["openid"],
                });
            }

            return Task.CompletedTask;
        });

        return options;
    }
}
