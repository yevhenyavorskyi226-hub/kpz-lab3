using System.Security.Claims;

namespace Kpz.Lab3.Api.Auth;

/// <summary>Ролі realm-у Keycloak (claim roles у маркері доступу).</summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string Dispatcher = "dispatcher";
    public const string Technician = "technician";
}

public static class Policies
{
    /// <summary>Будь-який працівник сервісу з відомою роллю.</summary>
    public const string Staff = nameof(Staff);

    /// <summary>Диспетчер або адміністратор: клієнти, створення й планування заявок.</summary>
    public const string Dispatch = nameof(Dispatch);

    /// <summary>Лише адміністратор: довідники майстрів і матеріалів, видалення клієнтів.</summary>
    public const string AdminOnly = nameof(AdminOnly);

    /// <summary>Ресурсна: призначений на заявку майстер, диспетчер або адміністратор.</summary>
    public const string ViewRequest = nameof(ViewRequest);

    /// <summary>Ресурсна: лише призначений майстер (або адміністратор) фіксує роботи й матеріали.</summary>
    public const string RecordWork = nameof(RecordWork);
}

/// <summary>Назви claim-ів у маркерах Keycloak (MapInboundClaims вимкнено, тож назви — як у JWT).</summary>
public static class KeycloakClaims
{
    public const string Subject = "sub";
    public const string Roles = "roles";
    public const string UserName = "preferred_username";
}

public static class ClaimsPrincipalExtensions
{
    public static string? GetUserId(this ClaimsPrincipal user) => user.FindFirstValue(KeycloakClaims.Subject);

    /// <summary>Користувач бачить лише власні заявки, якщо він майстер без ролей диспетчера чи адміністратора.</summary>
    public static bool SeesOnlyOwnRequests(this ClaimsPrincipal user)
        => !user.IsInRole(Roles.Admin) && !user.IsInRole(Roles.Dispatcher);
}
