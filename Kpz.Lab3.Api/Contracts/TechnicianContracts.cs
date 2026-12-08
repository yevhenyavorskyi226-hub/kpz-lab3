using System.ComponentModel.DataAnnotations;
using Kpz.Lab3.Api.Data.Entities;

namespace Kpz.Lab3.Api.Contracts;

/// <summary>Майстер. Ідентифікатор користувача Keycloak назовні не віддається — лише ознака HasAccount.</summary>
public sealed record TechnicianDto(int Id, string FullName, string Phone, string Specialization, bool IsActive, bool HasAccount);

public sealed record CreateTechnicianDto(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")] string Phone,
    [Required, StringLength(100, MinimumLength = 2)] string Specialization,
    [StringLength(64)] string? UserId);

public sealed record UpdateTechnicianDto(
    [Required, StringLength(150, MinimumLength = 2)] string FullName,
    [Required, RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")] string Phone,
    [Required, StringLength(100, MinimumLength = 2)] string Specialization,
    bool IsActive,
    [StringLength(64)] string? UserId);

/// <summary>Виїзд у календарі майстра.</summary>
public sealed record ScheduleItemDto(
    int RequestId, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    RequestStatus Status, RequestPriority Priority, string ClientName, string Address);

public sealed class TechnicianQuery : PageQuery
{
    [StringLength(100)]
    public string? Specialization { get; set; }

    public bool? IsActive { get; set; }

    protected override IReadOnlyCollection<string> SortFields { get; } = ["id", "fullName", "specialization"];
}

/// <summary>Період календаря майстра (за замовчуванням — 7 днів від сьогодні).</summary>
public sealed class ScheduleQuery : IValidatableObject
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is { } from && To is { } to)
        {
            if (to < from)
                yield return new ValidationResult("Дата To не може бути раніше From.", [nameof(To)]);
            else if (to.DayNumber - from.DayNumber > 62)
                yield return new ValidationResult("Період не може перевищувати 62 дні.", [nameof(To)]);
        }
    }
}
