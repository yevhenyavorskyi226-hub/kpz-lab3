using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Kpz.Lab3.Api.Contracts;

namespace Kpz.Lab3.Tests.Infrastructure;

/// <summary>Допоміжні методи: кожен тест створює власні дані з унікальними телефонами й датами.</summary>
public static class TestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static int _counter = Random.Shared.Next(1_000_000, 8_000_000);

    public static string UniquePhone() => $"+38097{Interlocked.Increment(ref _counter):D7}";

    /// <summary>Унікальна дата в майбутньому, щоб заявки різних тестів не перетинались у розкладі майстрів.</summary>
    public static DateOnly UniqueFutureDate() =>
        DateOnly.FromDateTime(DateTime.Today).AddDays(100 + Interlocked.Increment(ref _counter) % 20_000);

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static async Task<(ClientDto Client, AddressDto Address)> CreateClientWithAddressAsync(HttpClient dispatcher)
    {
        var created = await dispatcher.PostAsJsonAsync("/api/v1/clients",
            new CreateClientDto("Тестовий Клієнт", UniquePhone(), null), Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var client = await created.ReadAsync<ClientDto>();

        var address = await dispatcher.PostAsJsonAsync($"/api/v1/clients/{client.Id}/addresses",
            new CreateAddressDto("Львів", "вул. Тестова", "1", "2"), Json);
        Assert.Equal(HttpStatusCode.Created, address.StatusCode);
        return (client, await address.ReadAsync<AddressDto>());
    }

    public static async Task<RequestDto> CreateRequestAsync(
        HttpClient dispatcher, int? technicianId, DateOnly date, TimeOnly start, TimeOnly end)
    {
        var (client, address) = await CreateClientWithAddressAsync(dispatcher);
        var response = await dispatcher.PostAsJsonAsync("/api/v1/requests",
            new CreateRequestDto(client.Id, address.Id, technicianId, "Тече кран на кухні", date, start, end), Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadAsync<RequestDto>();
    }
}
