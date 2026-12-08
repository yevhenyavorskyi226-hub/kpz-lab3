using System.ComponentModel.DataAnnotations;

namespace Kpz.Lab3.Api.Contracts;

/// <summary>Сторінка результатів разом із метаданими пагінації.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

public enum SortDirection { Asc, Desc }

/// <summary>
/// Спільні параметри пагінації й сортування. Кожен ресурс задає власний перелік
/// полів сортування: невідоме поле — помилка валідації (400), а не мовчазне ігнорування.
/// </summary>
public abstract class PageQuery : IValidatableObject
{
    /// <summary>Номер сторінки, починаючи з 1.</summary>
    [Range(1, 100_000)]
    public int Page { get; set; } = 1;

    /// <summary>Кількість записів на сторінці (1–100).</summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    /// <summary>Поле сортування.</summary>
    public string? SortBy { get; set; }

    /// <summary>Напрям сортування: asc або desc.</summary>
    public SortDirection SortDir { get; set; } = SortDirection.Asc;

    protected abstract IReadOnlyCollection<string> SortFields { get; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SortBy is not null && !SortFields.Contains(SortBy, StringComparer.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                $"Допустимі значення: {string.Join(", ", SortFields)}.", [nameof(SortBy)]);
        }

        foreach (var result in ValidateFilters())
            yield return result;
    }

    protected virtual IEnumerable<ValidationResult> ValidateFilters() => [];
}
