namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>Витратний матеріал на складі сервісу.</summary>
public sealed class Material
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string Unit { get; set; }
    public decimal UnitPrice { get; set; }
    public int StockQuantity { get; set; }

    public ICollection<RequestMaterial> UsedIn { get; set; } = [];
}
