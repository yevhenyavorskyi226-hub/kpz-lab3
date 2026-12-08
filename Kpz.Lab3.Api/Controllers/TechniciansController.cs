using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Api.Controllers;

/// <summary>Майстри. Переглядати може будь-який працівник, змінювати — лише адміністратор.</summary>
[Authorize(Policy = Policies.Staff)]
public sealed class TechniciansController(ITechnicianService service, IAuthorizationService authz) : ApiControllerBase
{
    /// <summary>Повертає сторінку списку майстрів.</summary>
    /// <param name="query">Фільтри (спеціалізація, активність), пагінація та сортування (id, fullName, specialization).</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Сторінку сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<TechnicianDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<TechnicianDto>>> GetTechnicians(
        [FromQuery] TechnicianQuery query, CancellationToken ct)
        => Ok(await service.GetPageAsync(query, ct));

    /// <summary>Повертає майстра за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор майстра.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Майстра знайдено.</response>
    /// <response code="404">Майстра не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<TechnicianDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<TechnicianDto>> GetTechnician(int id, CancellationToken ct)
        => await service.GetByIdAsync(id, ct) is { } technician
            ? Ok(technician)
            : NotFoundProblem($"Майстра Id={id} не знайдено.");

    /// <summary>Додає майстра (лише адміністратор).</summary>
    /// <param name="dto">Дані майстра; UserId — id користувача в Keycloak, якщо майстер має обліковий запис.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Майстра створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="409">Телефон або обліковий запис уже використовується.</response>
    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType<TechnicianDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<TechnicianDto>> CreateTechnician(CreateTechnicianDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetTechnician), new { id = created.Id }, created);
    }

    /// <summary>Повністю замінює дані майстра (лише адміністратор).</summary>
    /// <param name="id">Ідентифікатор майстра.</param>
    /// <param name="dto">Нові дані майстра.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Дані оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Майстра не знайдено.</response>
    /// <response code="409">Дублікат телефону/облікового запису або деактивація майстра з відкритими заявками.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateTechnician(int id, UpdateTechnicianDto dto, CancellationToken ct)
        => await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFoundProblem($"Майстра Id={id} не знайдено.");

    /// <summary>Видаляє майстра (лише адміністратор).</summary>
    /// <param name="id">Ідентифікатор майстра.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Майстра видалено.</response>
    /// <response code="404">Майстра не знайдено.</response>
    /// <response code="409">Майстер має відкриті заявки.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteTechnician(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFoundProblem($"Майстра Id={id} не знайдено.");

    /// <summary>Календар виїздів майстра. Майстер бачить лише власний календар.</summary>
    /// <param name="id">Ідентифікатор майстра.</param>
    /// <param name="query">Період (за замовчуванням — 7 днів від сьогодні, не більше 62 днів).</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Календар сформовано.</response>
    /// <response code="400">Некоректний період.</response>
    /// <response code="403">Майстер запитує чужий календар.</response>
    /// <response code="404">Майстра не знайдено.</response>
    [HttpGet("{id:int}/schedule")]
    [ProducesResponseType<IReadOnlyList<ScheduleItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<ScheduleItemDto>>> GetSchedule(
        int id, [FromQuery] ScheduleQuery query, CancellationToken ct)
    {
        var owner = await service.FindOwnerAsync(id, ct);
        if (owner is null)
            return NotFoundProblem($"Майстра Id={id} не знайдено.");

        var result = await authz.AuthorizeAsync(User, owner, Policies.ViewRequest);
        if (!result.Succeeded)
            return Forbid();

        var from = query.From ?? DateOnly.FromDateTime(DateTime.Today);
        var to = query.To ?? from.AddDays(6);
        return Ok(await service.GetScheduleAsync(id, from, to, ct));
    }
}
