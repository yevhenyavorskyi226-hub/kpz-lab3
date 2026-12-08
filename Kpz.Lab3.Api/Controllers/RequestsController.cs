using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Api.Controllers;

/// <summary>
/// Заявки на виїзд. Диспетчер створює й планує заявки, майстер бачить лише свої,
/// переводить їх у роботу та фіксує виконані роботи й матеріали.
/// </summary>
[Authorize(Policy = Policies.Staff)]
public sealed class RequestsController(IRequestService service, IAuthorizationService authz) : ApiControllerBase
{
    /// <summary>Повертає сторінку заявок. Майстер отримує лише заявки, призначені на нього.</summary>
    /// <param name="query">Фільтри (статус, пріоритет, майстер, клієнт, період, текст), пагінація та сортування
    /// (scheduledDate — за замовчуванням спадно, id, priority, createdAt, totalAmount).</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Сторінку сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<RequestListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<RequestListItemDto>>> GetRequests(
        [FromQuery] RequestQuery query, CancellationToken ct)
    {
        var onlyFor = User.SeesOnlyOwnRequests() ? User.GetUserId() ?? "" : null;
        return Ok(await service.GetPageAsync(query, onlyFor, ct));
    }

    /// <summary>Повертає заявку з роботами й матеріалами.</summary>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Заявку знайдено.</response>
    /// <response code="403">Майстер запитує заявку, призначену на іншого майстра.</response>
    /// <response code="404">Заявку не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RequestDto>> GetRequest(int id, CancellationToken ct)
    {
        if (await AuthorizeRequestAsync(id, Policies.ViewRequest, ct) is { } denied)
            return denied;

        return await service.GetByIdAsync(id, ct) is { } request
            ? Ok(request)
            : NotFoundProblem($"Заявку Id={id} не знайдено.");
    }

    /// <summary>Створює заявку на виїзд (диспетчер).</summary>
    /// <param name="dto">Клієнт, адреса, опис, дата й часове вікно; майстра можна призначити одразу.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Заявку створено; Location містить її адресу.</response>
    /// <response code="400">Помилка валідації (порожній опис, вікно в минулому тощо).</response>
    /// <response code="409">Майстер уже зайнятий у цьому часовому вікні.</response>
    /// <response code="422">Клієнта не існує, адреса не належить клієнту або майстер неактивний.</response>
    [HttpPost]
    [Authorize(Policy = Policies.Dispatch)]
    [Consumes("application/json")]
    [ProducesResponseType<RequestDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<RequestDto>> CreateRequest(CreateRequestDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetRequest), new { id = created.Id }, created);
    }

    /// <summary>Повністю замінює опис, дату, вікно та пріоритет заявки (диспетчер).</summary>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="dto">Нові значення полів.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Заявку оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Заявку не знайдено.</response>
    /// <response code="409">Заявку закрито або майстер зайнятий у новому вікні.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.Dispatch)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateRequest(int id, UpdateRequestDto dto, CancellationToken ct)
        => await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFoundProblem($"Заявку Id={id} не знайдено.");

    /// <summary>Видаляє нову або скасовану заявку (диспетчер).</summary>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Заявку видалено.</response>
    /// <response code="404">Заявку не знайдено.</response>
    /// <response code="409">Заявка вже в роботі або виконана.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Dispatch)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteRequest(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFoundProblem($"Заявку Id={id} не знайдено.");

    /// <summary>Призначає майстра на заявку або знімає призначення (technicianId = null).</summary>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="dto">Ідентифікатор майстра.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Призначення збережено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Заявку не знайдено.</response>
    /// <response code="409">Майстер зайнятий у цьому вікні або заявка вже в роботі.</response>
    /// <response code="422">Майстра не існує або його деактивовано.</response>
    [HttpPut("{id:int}/technician")]
    [Authorize(Policy = Policies.Dispatch)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> AssignTechnician(int id, AssignTechnicianDto dto, CancellationToken ct)
        => await service.AssignAsync(id, dto.TechnicianId, ct) ? NoContent() : NotFoundProblem($"Заявку Id={id} не знайдено.");

    /// <summary>Змінює статус заявки: Assigned → InProgress → Completed або New/Assigned → Cancelled.</summary>
    /// <remarks>Майстер змінює статус лише своїх заявок і не може їх скасовувати.
    /// Під час закриття (Completed) розраховується сума за роботи й матеріали.</remarks>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="dto">Новий статус.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Статус змінено (або вже був таким).</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Заявку призначено на іншого майстра або майстер намагається скасувати заявку.</response>
    /// <response code="404">Заявку не знайдено.</response>
    /// <response code="409">Недопустимий перехід статусу.</response>
    /// <response code="422">Заявку закривають без жодної виконаної роботи.</response>
    [HttpPut("{id:int}/status")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto, CancellationToken ct)
    {
        if (await AuthorizeRequestAsync(id, Policies.ViewRequest, ct) is { } denied)
            return denied;
        if (dto.Status == RequestStatus.Cancelled && User.SeesOnlyOwnRequests())
            return Forbid();

        return await service.ChangeStatusAsync(id, dto.Status, ct) ? NoContent() : NotFoundProblem($"Заявку Id={id} не знайдено.");
    }

    /// <summary>Додає виконану роботу (лише призначений майстер).</summary>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="dto">Опис і вартість роботи.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Роботу додано; Location вказує на заявку.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Заявку призначено на іншого майстра.</response>
    /// <response code="404">Заявку не знайдено.</response>
    /// <response code="409">Заявка не в статусі InProgress.</response>
    [HttpPost("{id:int}/work-items")]
    [Consumes("application/json")]
    [ProducesResponseType<WorkItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<WorkItemDto>> AddWorkItem(int id, CreateWorkItemDto dto, CancellationToken ct)
    {
        if (await AuthorizeRequestAsync(id, Policies.RecordWork, ct) is { } denied)
            return denied;

        return await service.AddWorkItemAsync(id, dto, ct) is { } work
            ? CreatedAtAction(nameof(GetRequest), new { id }, work)
            : NotFoundProblem($"Заявку Id={id} не знайдено.");
    }

    /// <summary>Задає кількість використаного матеріалу (лише призначений майстер).</summary>
    /// <remarks>Склад коригується на різницю між новою та попередньою кількістю,
    /// тому повторний однаковий запит нічого не списує (PUT ідемпотентний).</remarks>
    /// <param name="id">Ідентифікатор заявки.</param>
    /// <param name="materialId">Ідентифікатор матеріалу.</param>
    /// <param name="dto">Підсумкова кількість.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Кількість збережено, склад скориговано.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="403">Заявку призначено на іншого майстра.</response>
    /// <response code="404">Заявку або матеріал не знайдено.</response>
    /// <response code="409">Заявка не в роботі або на складі недостатньо матеріалу.</response>
    [HttpPut("{id:int}/materials/{materialId:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> SetMaterial(int id, int materialId, SetMaterialQuantityDto dto, CancellationToken ct)
    {
        if (await AuthorizeRequestAsync(id, Policies.RecordWork, ct) is { } denied)
            return denied;

        return await service.SetMaterialAsync(id, materialId, dto.Quantity, ct)
            ? NoContent()
            : NotFoundProblem($"Заявку Id={id} або матеріал Id={materialId} не знайдено.");
    }

    /// <summary>Ресурсна авторизація: 404, якщо заявки немає; 403, якщо користувач не має до неї доступу.</summary>
    private async Task<ActionResult?> AuthorizeRequestAsync(int id, string policy, CancellationToken ct)
    {
        var owner = await service.FindOwnerAsync(id, ct);
        if (owner is null)
            return NotFoundProblem($"Заявку Id={id} не знайдено.");

        var result = await authz.AuthorizeAsync(User, owner, policy);
        return result.Succeeded ? null : Forbid();
    }
}
