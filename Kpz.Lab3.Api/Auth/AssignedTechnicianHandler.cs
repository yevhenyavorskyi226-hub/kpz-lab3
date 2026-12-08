using Microsoft.AspNetCore.Authorization;

namespace Kpz.Lab3.Api.Auth;

/// <summary>
/// Вимога ресурсної авторизації: доступ до заявки має призначений на неї майстер.
/// AllowDispatcher визначає, чи має доступ також диспетчер (перегляд — так, внесення робіт — ні).
/// </summary>
public sealed record AssignedTechnicianRequirement(bool AllowDispatcher) : IAuthorizationRequirement;

/// <summary>
/// Ресурс для перевірки: id користувача Keycloak майстра, призначеного на заявку
/// (або майстра, чий календар переглядають). Null — майстра не призначено.
/// </summary>
public sealed record TechnicianOwnedResource(string? TechnicianUserId);

/// <summary>
/// Обробник без стану: усе потрібне приходить у ClaimsPrincipal і ресурсі,
/// тому його зареєстровано як singleton.
/// </summary>
public sealed class AssignedTechnicianHandler
    : AuthorizationHandler<AssignedTechnicianRequirement, TechnicianOwnedResource>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AssignedTechnicianRequirement requirement,
        TechnicianOwnedResource resource)
    {
        var user = context.User;
        var userId = user.GetUserId();

        var allowed = user.IsInRole(Roles.Admin)
            || (requirement.AllowDispatcher && user.IsInRole(Roles.Dispatcher))
            || (user.IsInRole(Roles.Technician) && userId is not null && userId == resource.TechnicianUserId);

        if (allowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
