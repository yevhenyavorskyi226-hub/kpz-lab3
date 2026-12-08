using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Api.Controllers;

/// <summary>Клієнти та їхні адреси. Доступно диспетчерам і адміністраторам.</summary>
[Authorize(Policy = Policies.Dispatch)]
public sealed class ClientsController(IClientService service) : ApiControllerBase
{
    /// <summary>Повертає сторінку списку клієнтів.</summary>
    /// <param name="query">Пошук, пагінація та сортування (id, fullName, phone).</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Сторінку сформовано.</response>
    /// <response code="400">Некоректні параметри пагінації чи сортування.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<ClientListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<ClientListItemDto>>> GetClients(
        [FromQuery] ClientQuery query, CancellationToken ct)
        => Ok(await service.GetPageAsync(query, ct));

    /// <summary>Повертає клієнта з адресами.</summary>
    /// <param name="id">Ідентифікатор клієнта.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Клієнта знайдено.</response>
    /// <response code="404">Клієнта не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ClientDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<ClientDto>> GetClient(int id, CancellationToken ct)
        => await service.GetByIdAsync(id, ct) is { } client
            ? Ok(client)
            : NotFoundProblem($"Клієнта Id={id} не знайдено.");

    /// <summary>Реєструє нового клієнта.</summary>
    /// <param name="dto">ПІБ, телефон (+380XXXXXXXXX) та e-mail.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Клієнта створено; заголовок Location містить його адресу.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="409">Клієнт із таким телефоном уже існує.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ClientDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<ClientDto>> CreateClient(CreateClientDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetClient), new { id = created.Id }, created);
    }

    /// <summary>Повністю замінює дані клієнта.</summary>
    /// <param name="id">Ідентифікатор клієнта.</param>
    /// <param name="dto">Нові дані клієнта.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Дані оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Клієнта не знайдено.</response>
    /// <response code="409">Телефон належить іншому клієнту.</response>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateClient(int id, UpdateClientDto dto, CancellationToken ct)
        => await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFoundProblem($"Клієнта Id={id} не знайдено.");

    /// <summary>Видаляє клієнта разом з адресами (лише адміністратор).</summary>
    /// <param name="id">Ідентифікатор клієнта.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Клієнта видалено.</response>
    /// <response code="404">Клієнта не знайдено.</response>
    /// <response code="409">Клієнт має заявки, тому його не можна видалити.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteClient(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFoundProblem($"Клієнта Id={id} не знайдено.");

    /// <summary>Повертає адреси клієнта.</summary>
    /// <param name="id">Ідентифікатор клієнта.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Список адрес.</response>
    /// <response code="404">Клієнта не знайдено.</response>
    [HttpGet("{id:int}/addresses")]
    [ProducesResponseType<IReadOnlyList<AddressDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<AddressDto>>> GetAddresses(int id, CancellationToken ct)
        => await service.GetAddressesAsync(id, ct) is { } addresses
            ? Ok(addresses)
            : NotFoundProblem($"Клієнта Id={id} не знайдено.");

    /// <summary>Додає клієнту адресу виїзду.</summary>
    /// <param name="id">Ідентифікатор клієнта.</param>
    /// <param name="dto">Місто, вулиця, будинок, квартира.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Адресу додано; Location вказує на список адрес клієнта.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Клієнта не знайдено.</response>
    [HttpPost("{id:int}/addresses")]
    [Consumes("application/json")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AddressDto>> AddAddress(int id, CreateAddressDto dto, CancellationToken ct)
        => await service.AddAddressAsync(id, dto, ct) is { } address
            ? CreatedAtAction(nameof(GetAddresses), new { id }, address)
            : NotFoundProblem($"Клієнта Id={id} не знайдено.");
}
