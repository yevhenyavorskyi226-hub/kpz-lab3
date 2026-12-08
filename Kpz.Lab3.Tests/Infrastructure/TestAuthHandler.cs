using System.Security.Claims;
using System.Text.Encodings.Web;
using Kpz.Lab3.Api.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kpz.Lab3.Tests.Infrastructure;

/// <summary>
/// Тестова схема автентифікації замість Keycloak: користувача описують заголовки
/// X-Test-User (claim sub) та X-Test-Roles (ролі через кому). Без заголовка запит анонімний.
/// Claim-и мають ті самі назви, що й у маркерах Keycloak, тож політики перевіряються як у бою.
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(UserHeader, out var user))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim> { new(KeycloakClaims.Subject, user.ToString()), new(KeycloakClaims.UserName, user.ToString()) };
        foreach (var role in Request.Headers[RolesHeader].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
            claims.Add(new Claim(KeycloakClaims.Roles, role.Trim()));

        var identity = new ClaimsIdentity(claims, SchemeName, KeycloakClaims.UserName, KeycloakClaims.Roles);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
