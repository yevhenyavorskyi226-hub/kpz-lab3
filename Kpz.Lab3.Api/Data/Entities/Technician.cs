namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>Майстер виїзного сервісу.</summary>
public sealed class Technician
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public required string Specialization { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Ідентифікатор користувача в Keycloak (claim sub). Null — майстер ще не має облікового запису.</summary>
    public string? UserId { get; set; }

    public ICollection<ServiceRequest> Requests { get; set; } = [];
}
