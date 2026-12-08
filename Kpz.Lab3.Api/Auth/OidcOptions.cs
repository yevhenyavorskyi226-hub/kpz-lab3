namespace Kpz.Lab3.Api.Auth;

/// <summary>Налаштування постачальника OpenID Connect (секція Oidc в appsettings).</summary>
public sealed class OidcOptions
{
    public const string Section = "Oidc";

    /// <summary>Адреса realm-у Keycloak, напр. http://localhost:8080/realms/kpz.</summary>
    public required string Authority { get; init; }

    /// <summary>Ідентифікатор API, який має бути в claim aud маркера доступу.</summary>
    public required string Audience { get; init; }

    /// <summary>Публічний клієнт (без секрету) для інтерфейсу документації: Authorization Code + PKCE.</summary>
    public string DocsClientId { get; init; } = "kpz-docs";

    /// <summary>Дозволити HTTP для документа виявлення (лише локальний Keycloak у Development).</summary>
    public bool RequireHttpsMetadata { get; init; } = true;
}
