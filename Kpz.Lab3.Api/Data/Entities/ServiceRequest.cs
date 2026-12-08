namespace Kpz.Lab3.Api.Data.Entities;

public enum RequestStatus { New, Assigned, InProgress, Completed, Cancelled }

public enum RequestPriority { Low, Normal, High, Urgent }

/// <summary>Заявка на виїзну послугу.</summary>
public sealed class ServiceRequest
{
    public int Id { get; set; }

    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public int AddressId { get; set; }
    public Address Address { get; set; } = null!;

    /// <summary>Null, поки диспетчер не призначив майстра.</summary>
    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }

    public required string Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateOnly ScheduledDate { get; set; }
    public TimeOnly SlotStart { get; set; }
    public TimeOnly SlotEnd { get; set; }
    public RequestStatus Status { get; set; }

    public RequestPriority Priority { get; set; } = RequestPriority.Normal;

    /// <summary>Сума за роботи й матеріали; рахується під час закриття заявки.</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>rowversion: захищає від одночасної зміни заявки двома диспетчерами.</summary>
    public byte[] Version { get; set; } = [];

    public ICollection<WorkItem> WorkItems { get; set; } = [];
    public ICollection<RequestMaterial> Materials { get; set; } = [];
}
