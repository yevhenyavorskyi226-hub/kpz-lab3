using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kpz.Lab3.Api.Controllers;

/// <summary>Склад матеріалів. Переглядати може будь-який працівник, змінювати — лише адміністратор.</summary>
[Authorize(Policy = Policies.Staff)]
public sealed class MaterialsController(IMaterialService service) : ApiControllerBase
{
    /// <summary>Повертає сторінку каталогу матеріалів.</summary>
    /// <param name="query">Пошук, фільтр залишку, пагінація та сортування (id, code, name, unitPrice, stockQuantity).</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Сторінку сформовано.</response>
    /// <response code="400">Некоректні параметри запиту.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<MaterialDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<MaterialDto>>> GetMaterials(
        [FromQuery] MaterialQuery query, CancellationToken ct)
        => Ok(await service.GetPageAsync(query, ct));

    /// <summary>Повертає матеріал за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор матеріалу.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="200">Матеріал знайдено.</response>
    /// <response code="404">Матеріал не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<MaterialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<MaterialDto>> GetMaterial(int id, CancellationToken ct)
        => await service.GetByIdAsync(id, ct) is { } material
            ? Ok(material)
            : NotFoundProblem($"Матеріал Id={id} не знайдено.");

    /// <summary>Додає матеріал до каталогу (лише адміністратор).</summary>
    /// <param name="dto">Артикул, назва, одиниця, ціна та залишок.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="201">Матеріал створено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="409">Матеріал із таким артикулом уже існує.</response>
    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType<MaterialDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<MaterialDto>> CreateMaterial(CreateMaterialDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetMaterial), new { id = created.Id }, created);
    }

    /// <summary>Повністю замінює дані матеріалу (лише адміністратор).</summary>
    /// <param name="id">Ідентифікатор матеріалу.</param>
    /// <param name="dto">Нові дані матеріалу.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Дані оновлено.</response>
    /// <response code="400">Помилка валідації.</response>
    /// <response code="404">Матеріал не знайдено.</response>
    /// <response code="409">Артикул належить іншому матеріалу.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> UpdateMaterial(int id, UpdateMaterialDto dto, CancellationToken ct)
        => await service.UpdateAsync(id, dto, ct) ? NoContent() : NotFoundProblem($"Матеріал Id={id} не знайдено.");

    /// <summary>Видаляє матеріал (лише адміністратор).</summary>
    /// <param name="id">Ідентифікатор матеріалу.</param>
    /// <param name="ct">Токен скасування.</param>
    /// <response code="204">Матеріал видалено.</response>
    /// <response code="404">Матеріал не знайдено.</response>
    /// <response code="409">Матеріал уже використано в заявках.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<IActionResult> DeleteMaterial(int id, CancellationToken ct)
        => await service.DeleteAsync(id, ct) ? NoContent() : NotFoundProblem($"Матеріал Id={id} не знайдено.");
}
