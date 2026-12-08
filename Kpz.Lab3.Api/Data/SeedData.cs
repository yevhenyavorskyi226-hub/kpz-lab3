using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Data;

/// <summary>
/// Тестові дані: клієнти з адресами та заявки з роботами й матеріалами.
/// Кількість заявок задається в конфігурації (Seed:RequestCount), щоб для
/// навантажувального тестування можна було наповнити БД десятками тисяч рядків.
/// </summary>
public static class SeedData
{
    public static async Task SeedAsync(DbContext context, int requestCount, CancellationToken ct)
    {
        if (await context.Set<Client>().AnyAsync(ct))
            return;

        var clients = BuildClients(Math.Max(8, requestCount / 25));
        AddRequests(clients, requestCount);

        // Великий граф зберігаємо частинами: так EF не тримає в трекері всі рядки одразу.
        context.ChangeTracker.AutoDetectChangesEnabled = false;
        foreach (var chunk in clients.Chunk(200))
        {
            context.AddRange(chunk);
            await context.SaveChangesAsync(ct);
            context.ChangeTracker.Clear();
        }

        context.ChangeTracker.AutoDetectChangesEnabled = true;
    }

    // Типові роботи й матеріали для кожного майстра (ключ — TechnicianId).
    private static readonly Dictionary<int, (string Description, decimal Price)[]> WorksByTechnician = new()
    {
        [1] = [("Заміна змішувача", 450m), ("Усунення протікання труби", 600m), ("Встановлення бойлера", 1200m)],
        [2] = [("Заміна розетки", 250m), ("Прокладання кабелю", 800m), ("Заміна автомата в щитку", 350m)],
        [3] = [("Чистка кондиціонера", 700m), ("Дозаправка фреоном", 900m), ("Монтаж кондиціонера", 2500m)],
        [4] = [("Діагностика пральної машини", 300m), ("Заміна ТЕНа", 650m), ("Ремонт дверцят", 400m)],
    };

    private static readonly Dictionary<int, int[]> MaterialsByTechnician = new()
    {
        [1] = [1, 2, 6],
        [2] = [3, 4, 8],
        [3] = [5, 6],
        [4] = [7, 6],
    };

    private static readonly string[] Problems =
    [
        "Тече кран на кухні",
        "Не працює розетка у вітальні",
        "Кондиціонер не охолоджує",
        "Пральна машина не гріє воду",
        "Капає труба під раковиною",
        "Вибиває автомат при ввімкненні чайника",
        "Потрібна сезонна чистка кондиціонера",
        "Не закриваються дверцята пральної машини",
    ];

    private static readonly RequestStatus[] Statuses =
    [
        RequestStatus.Completed, RequestStatus.Completed, RequestStatus.InProgress, RequestStatus.Assigned,
        RequestStatus.Completed, RequestStatus.Cancelled, RequestStatus.Completed, RequestStatus.New,
    ];

    private static readonly string[] FirstNames =
        ["Марія", "Петро", "Оксана", "Тарас", "Ірина", "Андрій", "Наталія", "Юрій", "Олена", "Богдан"];

    private static readonly string[] LastNames =
        ["Шевченко", "Іваненко", "Бондар", "Гнатюк", "Савчук", "Литвин", "Романюк", "Кравець", "Мороз", "Ткаченко"];

    private static readonly (string City, string Street)[] Streets =
    [
        ("Львів", "вул. Городоцька"), ("Львів", "вул. Наукова"), ("Винники", "вул. Галицька"),
        ("Львів", "просп. Червоної Калини"), ("Львів", "вул. Зелена"), ("Львів", "вул. Сихівська"),
        ("Брюховичі", "вул. Лісна"), ("Львів", "вул. Стрийська"), ("Пустомити", "вул. Глинська"),
    ];

    private static List<Client> BuildClients(int count)
    {
        var clients = new List<Client>(count);
        for (var i = 0; i < count; i++)
        {
            var client = new Client
            {
                FullName = $"{FirstNames[i % FirstNames.Length]} {LastNames[i / FirstNames.Length % LastNames.Length]}",
                Phone = $"+38050{1000001 + i}",
                Email = i % 3 == 0 ? null : $"client{i + 1}@example.com",
            };

            // Кожен третій клієнт має дві адреси.
            for (var a = 0; a < (i % 3 == 1 ? 2 : 1); a++)
            {
                var (city, street) = Streets[(i + a) % Streets.Length];
                client.Addresses.Add(new Address
                {
                    City = city, Street = street, Building = (i % 150 + 1).ToString(),
                    Apartment = a == 0 ? (i % 90 + 1).ToString() : null,
                });
            }

            clients.Add(client);
        }

        return clients;
    }

    private static void AddRequests(List<Client> clients, int count)
    {
        // Фіксоване зерно: при кожному наповненні отримуємо ті самі дані.
        var random = new Random(42);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        for (var i = 0; i < count; i++)
        {
            var client = clients[i % clients.Count];
            var addresses = client.Addresses.ToList();
            var technicianId = i % 4 + 1;
            var status = Statuses[i % Statuses.Length];
            var slotStart = new TimeOnly(9 + i % 4 * 2, 0);

            // Закриті заявки — у минулому (до року тому), відкриті — на найближчі тижні.
            var dayOffset = status is RequestStatus.Completed or RequestStatus.Cancelled
                ? -(i % 365 + 1)
                : i % 30;

            var request = new ServiceRequest
            {
                Address = addresses[i % addresses.Count],
                TechnicianId = status == RequestStatus.New ? null : technicianId,
                Description = Problems[(technicianId - 1) + (i / 4 % 2) * 4],
                CreatedAt = DateTime.UtcNow.AddDays(dayOffset - 3),
                ScheduledDate = today.AddDays(dayOffset),
                SlotStart = slotStart,
                SlotEnd = slotStart.AddHours(2),
                Status = status,
                Priority = (RequestPriority)(i * 3 % 4),
            };

            if (status is RequestStatus.Completed or RequestStatus.InProgress)
                AddWorkAndMaterials(request, technicianId, random);

            client.Requests.Add(request);
        }
    }

    private static void AddWorkAndMaterials(ServiceRequest request, int technicianId, Random random)
    {
        var works = WorksByTechnician[technicianId];
        var workCount = random.Next(1, 3);
        for (var w = 0; w < workCount; w++)
        {
            var (description, price) = works[(w + random.Next(works.Length)) % works.Length];
            request.WorkItems.Add(new WorkItem { Description = description, Price = price });
        }

        var materialIds = MaterialsByTechnician[technicianId];
        var materialCount = random.Next(1, materialIds.Length + 1);
        foreach (var materialId in materialIds.Take(materialCount))
        {
            request.Materials.Add(new RequestMaterial
            {
                MaterialId = materialId,
                Quantity = random.Next(1, 6),
                UnitPrice = ReferenceData.Materials.Single(m => m.Id == materialId).UnitPrice,
            });
        }

        // Сума виставляється лише після закриття заявки.
        if (request.Status == RequestStatus.Completed)
        {
            request.TotalAmount = request.WorkItems.Sum(x => x.Price)
                + request.Materials.Sum(x => x.Quantity * x.UnitPrice);
        }
    }
}
