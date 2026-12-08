namespace Kpz.Lab3.Api.Data.Entities;

/// <summary>
/// Матеріал, використаний у заявці. Проміжна сутність зв'язку багато-до-багатьох
/// ServiceRequests ↔ Materials. UnitPrice фіксує ціну на момент виконання робіт.
/// </summary>
public sealed class RequestMaterial
{
    public int RequestId { get; set; }
    public ServiceRequest Request { get; set; } = null!;

    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
