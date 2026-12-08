using System.ComponentModel.DataAnnotations;
using Kpz.Lab3.Api.Data.Entities;

namespace Kpz.Lab3.Api.Contracts;

/// <summary>Рядок списку заявок.</summary>
public sealed record RequestListItemDto(
    int Id, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    RequestStatus Status, RequestPriority Priority,
    string ClientName, string Address, string? TechnicianName, decimal TotalAmount);

/// <summary>Заявка з роботами й матеріалами.</summary>
public sealed record RequestDto(
    int Id, int ClientId, string ClientName, string ClientPhone,
    int AddressId, string Address, int? TechnicianId, string? TechnicianName,
    string Description, DateTime CreatedAt, DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    RequestStatus Status, RequestPriority Priority, decimal TotalAmount,
    IReadOnlyList<WorkItemDto> WorkItems, IReadOnlyList<RequestMaterialDto> Materials);

public sealed record WorkItemDto(int Id, string Description, decimal Price);

public sealed record RequestMaterialDto(int MaterialId, string Code, string Name, int Quantity, decimal UnitPrice);

/// <summary>Слот виїзду: дата й часове вікно. Спільні правила для створення та оновлення.</summary>
public abstract record SlotDto(DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SlotEnd <= SlotStart)
            yield return new ValidationResult("Кінець вікна має бути пізніше за початок.", [nameof(SlotEnd)]);

        if (ScheduledDate < DateOnly.FromDateTime(DateTime.Today))
            yield return new ValidationResult("Дата виїзду не може бути в минулому.", [nameof(ScheduledDate)]);
    }
}

public sealed record CreateRequestDto(
    [Range(1, int.MaxValue)] int ClientId,
    [Range(1, int.MaxValue)] int AddressId,
    [Range(1, int.MaxValue)] int? TechnicianId,
    [Required(ErrorMessage = "Опис проблеми є обов'язковим.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Опис має містити від 5 до 1000 символів.")]
    string Description,
    DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    [EnumDataType(typeof(RequestPriority))] RequestPriority Priority = RequestPriority.Normal)
    : SlotDto(ScheduledDate, SlotStart, SlotEnd);

/// <summary>Повна заміна полів заявки, які редагує диспетчер (PUT).</summary>
public sealed record UpdateRequestDto(
    [Required, StringLength(1000, MinimumLength = 5)] string Description,
    DateOnly ScheduledDate, TimeOnly SlotStart, TimeOnly SlotEnd,
    [EnumDataType(typeof(RequestPriority))] RequestPriority Priority)
    : SlotDto(ScheduledDate, SlotStart, SlotEnd);

/// <summary>Призначення майстра; null знімає призначення.</summary>
public sealed record AssignTechnicianDto([Range(1, int.MaxValue)] int? TechnicianId);

public sealed record ChangeStatusDto([EnumDataType(typeof(RequestStatus))] RequestStatus Status);

public sealed record CreateWorkItemDto(
    [Required, StringLength(300, MinimumLength = 3)] string Description,
    [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Ціна має бути від 0 до 1 000 000.")] decimal Price);

/// <summary>Кількість матеріалу в заявці. PUT задає підсумкове значення, тому повтор не списує склад вдруге.</summary>
public sealed record SetMaterialQuantityDto([Range(1, 10_000)] int Quantity);

public sealed class RequestQuery : PageQuery
{
    public RequestStatus? Status { get; set; }
    public RequestPriority? Priority { get; set; }

    [Range(1, int.MaxValue)]
    public int? TechnicianId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ClientId { get; set; }

    /// <summary>Дата виїзду від (включно).</summary>
    public DateOnly? From { get; set; }

    /// <summary>Дата виїзду до (включно).</summary>
    public DateOnly? To { get; set; }

    /// <summary>Пошук в описі проблеми.</summary>
    [StringLength(100)]
    public string? Search { get; set; }

    protected override IReadOnlyCollection<string> SortFields { get; } = ["id", "scheduledDate", "priority", "createdAt", "totalAmount"];

    protected override IEnumerable<ValidationResult> ValidateFilters()
    {
        if (From is { } from && To is { } to && to < from)
            yield return new ValidationResult("Дата To не може бути раніше From.", [nameof(To)]);
    }
}
