using System.ComponentModel.DataAnnotations;

namespace Kpz.Lab3.Api.Contracts;

public sealed record MaterialDto(int Id, string Code, string Name, string Unit, decimal UnitPrice, int StockQuantity);

public sealed record CreateMaterialDto(
    [Required, RegularExpression("^[A-Z0-9-]{2,20}$", ErrorMessage = "Артикул: 2–20 символів A–Z, 0–9 або '-'.")] string Code,
    [Required, StringLength(150, MinimumLength = 2)] string Name,
    [Required, StringLength(10)] string Unit,
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ціна має бути від 0 до 1 000 000.")] decimal UnitPrice,
    [Range(0, 1_000_000)] int StockQuantity);

public sealed record UpdateMaterialDto(
    [Required, RegularExpression("^[A-Z0-9-]{2,20}$", ErrorMessage = "Артикул: 2–20 символів A–Z, 0–9 або '-'.")] string Code,
    [Required, StringLength(150, MinimumLength = 2)] string Name,
    [Required, StringLength(10)] string Unit,
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ціна має бути від 0 до 1 000 000.")] decimal UnitPrice,
    [Range(0, 1_000_000)] int StockQuantity);

public sealed class MaterialQuery : PageQuery
{
    /// <summary>Пошук за артикулом або назвою.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    /// <summary>Лише позиції із залишком, меншим за вказаний.</summary>
    [Range(1, 1_000_000)]
    public int? StockBelow { get; set; }

    protected override IReadOnlyCollection<string> SortFields { get; } = ["id", "code", "name", "unitPrice", "stockQuantity"];
}
