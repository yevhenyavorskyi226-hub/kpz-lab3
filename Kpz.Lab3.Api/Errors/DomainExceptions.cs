namespace Kpz.Lab3.Api.Errors;

/// <summary>
/// Запит коректний, але суперечить поточному стану даних (дублікат, зайнятий майстер,
/// недопустимий перехід статусу, недостатній залишок) — 409 Conflict.
/// </summary>
public sealed class ConflictException(string title, string detail) : Exception(detail)
{
    public string Title { get; } = title;
}

/// <summary>
/// Дані синтаксично правильні, але порушують бізнес-правило, яке не залежить від
/// стану інших запитів (адреса чужого клієнта, неактивний майстер) — 422 Unprocessable Entity.
/// </summary>
public sealed class BusinessRuleException(string title, string detail) : Exception(detail)
{
    public string Title { get; } = title;
}
