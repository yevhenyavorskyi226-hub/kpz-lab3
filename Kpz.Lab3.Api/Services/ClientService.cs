using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Services;

public interface IClientService
{
    Task<PagedResult<ClientListItemDto>> GetPageAsync(ClientQuery query, CancellationToken ct);
    Task<ClientDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateClientDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);

    /// <summary>Null — клієнта не існує.</summary>
    Task<IReadOnlyList<AddressDto>?> GetAddressesAsync(int clientId, CancellationToken ct);

    /// <summary>Null — клієнта не існує.</summary>
    Task<AddressDto?> AddAddressAsync(int clientId, CreateAddressDto dto, CancellationToken ct);
}

public sealed class ClientService(KpzDbContext db, ILogger<ClientService> logger) : IClientService
{
    public Task<PagedResult<ClientListItemDto>> GetPageAsync(ClientQuery q, CancellationToken ct)
    {
        var query = db.Clients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(c => c.FullName.Contains(q.Search) || c.Phone.Contains(q.Search));

        var sorted = q.SortBy?.ToLowerInvariant() switch
        {
            "fullname" => query.OrderBy(c => c.FullName, q.SortDir).ThenBy(c => c.Id),
            "phone" => query.OrderBy(c => c.Phone, q.SortDir).ThenBy(c => c.Id),
            _ => query.OrderBy(c => c.Id, q.SortDir),
        };

        return sorted.Select(Mapping.ClientListItem).ToPagedResultAsync(q, ct);
    }

    public async Task<ClientDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var client = await db.Clients.AsNoTracking()
            .Include(c => c.Addresses)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        return client?.ToDto();
    }

    public async Task<ClientDto> CreateAsync(CreateClientDto dto, CancellationToken ct)
    {
        await EnsurePhoneIsFreeAsync(dto.Phone, exceptId: null, ct);

        var client = new Client { FullName = dto.FullName.Trim(), Phone = dto.Phone, Email = dto.Email };
        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Створено клієнта {ClientId}", client.Id);
        return client.ToDto();
    }

    public async Task<bool> UpdateAsync(int id, UpdateClientDto dto, CancellationToken ct)
    {
        var client = await db.Clients.FindAsync([id], ct);
        if (client is null)
            return false;

        await EnsurePhoneIsFreeAsync(dto.Phone, exceptId: id, ct);

        client.FullName = dto.FullName.Trim();
        client.Phone = dto.Phone;
        client.Email = dto.Email;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var client = await db.Clients.FindAsync([id], ct);
        if (client is null)
            return false;

        // Заявки — історія роботи сервісу (FK Restrict), тому клієнта з заявками не видаляємо.
        if (await db.ServiceRequests.AnyAsync(r => r.ClientId == id, ct))
            throw new ConflictException("Клієнт має заявки",
                $"Клієнта Id={id} не можна видалити: за ним зареєстровано заявки.");

        db.Clients.Remove(client);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<AddressDto>?> GetAddressesAsync(int clientId, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
            return null;

        return await db.Addresses.AsNoTracking()
            .Where(a => a.ClientId == clientId)
            .OrderBy(a => a.Id)
            .Select(Mapping.Address)
            .ToListAsync(ct);
    }

    public async Task<AddressDto?> AddAddressAsync(int clientId, CreateAddressDto dto, CancellationToken ct)
    {
        if (!await db.Clients.AnyAsync(c => c.Id == clientId, ct))
            return null;

        var address = new Address
        {
            ClientId = clientId, City = dto.City.Trim(), Street = dto.Street.Trim(),
            Building = dto.Building.Trim(), Apartment = dto.Apartment?.Trim(),
        };
        db.Addresses.Add(address);
        await db.SaveChangesAsync(ct);
        return address.ToDto();
    }

    private async Task EnsurePhoneIsFreeAsync(string phone, int? exceptId, CancellationToken ct)
    {
        if (await db.Clients.AnyAsync(c => c.Phone == phone && c.Id != exceptId, ct))
            throw new ConflictException("Такий клієнт уже існує", $"Клієнт із телефоном {phone} уже зареєстрований.");
    }
}
