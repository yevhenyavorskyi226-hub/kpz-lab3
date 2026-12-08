namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>Робота, яку майстер виконав за заявкою.</summary>
public sealed class WorkItem
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public ServiceRequest Request { get; set; } = null!;

    public required string Description { get; set; }
    public decimal Price { get; set; }
}
