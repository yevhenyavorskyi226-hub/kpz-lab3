namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>Адреса клієнта, куди виїжджає майстер. Один клієнт може мати кілька адрес.</summary>
public sealed class Address
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;

    public required string City { get; set; }
    public required string Street { get; set; }
    public required string Building { get; set; }
    public string? Apartment { get; set; }

    public ICollection<ServiceRequest> Requests { get; set; } = [];
}
