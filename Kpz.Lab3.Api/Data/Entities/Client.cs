namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>Клієнт, якого реєструє диспетчер.</summary>
public sealed class Client
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public string? Email { get; set; }

    public ICollection<Address> Addresses { get; set; } = [];
    public ICollection<ServiceRequest> Requests { get; set; } = [];
}
