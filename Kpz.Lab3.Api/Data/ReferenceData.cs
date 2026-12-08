using Kpz.Lab3.Api.Data.Entities;

namespace Kpz.Lab3.Api.Data;

/// <summary>
/// Сталі довідники для HasData. Значення мають бути незмінними між збірками:
/// інакше кожна збірка змінювала б модель і Migrate падав би з PendingModelChangesWarning.
/// </summary>
public static class ReferenceData
{
    /// <summary>Фіксовані id користувачів-майстрів із keycloak/kpz-realm.json.</summary>
    public static class KeycloakUsers
    {
        public const string Technician1 = "11111111-1111-1111-1111-000000000001";
        public const string Technician2 = "11111111-1111-1111-1111-000000000002";
    }

    public static readonly Technician[] Technicians =
    [
        new() { Id = 1, FullName = "Олег Ковальчук", Phone = "+380671112201", Specialization = "Сантехніка", UserId = KeycloakUsers.Technician1 },
        new() { Id = 2, FullName = "Ігор Мельник", Phone = "+380671112202", Specialization = "Електрика", UserId = KeycloakUsers.Technician2 },
        new() { Id = 3, FullName = "Андрій Бойко", Phone = "+380671112203", Specialization = "Кондиціонери" },
        new() { Id = 4, FullName = "Василь Ткачук", Phone = "+380671112204", Specialization = "Побутова техніка" },
    ];

    public static readonly Material[] Materials =
    [
        new() { Id = 1, Code = "PIPE-20", Name = "Труба PPR 20 мм", Unit = "м", UnitPrice = 45.00m, StockQuantity = 200 },
        new() { Id = 2, Code = "FIT-20", Name = "Фітинг PPR 20 мм", Unit = "шт", UnitPrice = 18.50m, StockQuantity = 300 },
        new() { Id = 3, Code = "CAB-25", Name = "Кабель ВВГ 3x2.5", Unit = "м", UnitPrice = 52.00m, StockQuantity = 500 },
        new() { Id = 4, Code = "SOCK-01", Name = "Розетка подвійна", Unit = "шт", UnitPrice = 145.00m, StockQuantity = 60 },
        new() { Id = 5, Code = "FREON-410", Name = "Фреон R410A", Unit = "кг", UnitPrice = 650.00m, StockQuantity = 40 },
        new() { Id = 6, Code = "SEAL-01", Name = "Герметик силіконовий", Unit = "шт", UnitPrice = 120.00m, StockQuantity = 80 },
        new() { Id = 7, Code = "HEAT-2K", Name = "ТЕН 2 кВт", Unit = "шт", UnitPrice = 890.00m, StockQuantity = 15 },
        new() { Id = 8, Code = "BRK-16", Name = "Автомат 16 А", Unit = "шт", UnitPrice = 210.00m, StockQuantity = 50 },
    ];
}
