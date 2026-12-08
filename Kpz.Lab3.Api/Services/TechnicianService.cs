using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Services;

public interface ITechnicianService
{
    Task<PagedResult<TechnicianDto>> GetPageAsync(TechnicianQuery query, CancellationToken ct);
    Task<TechnicianDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<TechnicianDto> CreateAsync(CreateTechnicianDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateTechnicianDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);

    /// <summary>Власник календаря для ресурсної авторизації; null — майстра не існує.</summary>
    Task<TechnicianOwnedResource?> FindOwnerAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<ScheduleItemDto>> GetScheduleAsync(int id, DateOnly from, DateOnly to, CancellationToken ct);
}

public sealed class TechnicianService(KpzDbContext db) : ITechnicianService
{
    private static readonly RequestStatus[] OpenStatuses = [RequestStatus.Assigned, RequestStatus.InProgress];

    public Task<PagedResult<TechnicianDto>> GetPageAsync(TechnicianQuery q, CancellationToken ct)
    {
        var query = db.Technicians.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Specialization))
            query = query.Where(t => t.Specialization.Contains(q.Specialization));
        if (q.IsActive is { } isActive)
            query = query.Where(t => t.IsActive == isActive);

        var sorted = q.SortBy?.ToLowerInvariant() switch
        {
            "fullname" => query.OrderBy(t => t.FullName, q.SortDir).ThenBy(t => t.Id),
            "specialization" => query.OrderBy(t => t.Specialization, q.SortDir).ThenBy(t => t.Id),
            _ => query.OrderBy(t => t.Id, q.SortDir),
        };

        return sorted.Select(Mapping.Technician).ToPagedResultAsync(q, ct);
    }

    public Task<TechnicianDto?> GetByIdAsync(int id, CancellationToken ct)
        => db.Technicians.AsNoTracking().Where(t => t.Id == id).Select(Mapping.Technician).FirstOrDefaultAsync(ct);

    public async Task<TechnicianDto> CreateAsync(CreateTechnicianDto dto, CancellationToken ct)
    {
        await EnsureUniqueAsync(dto.Phone, dto.UserId, exceptId: null, ct);

        var technician = new Technician
        {
            FullName = dto.FullName.Trim(), Phone = dto.Phone,
            Specialization = dto.Specialization.Trim(), UserId = dto.UserId,
        };
        db.Technicians.Add(technician);
        await db.SaveChangesAsync(ct);
        return technician.ToDto();
    }

    public async Task<bool> UpdateAsync(int id, UpdateTechnicianDto dto, CancellationToken ct)
    {
        var technician = await db.Technicians.FindAsync([id], ct);
        if (technician is null)
            return false;

        await EnsureUniqueAsync(dto.Phone, dto.UserId, exceptId: id, ct);

        if (technician.IsActive && !dto.IsActive && await HasOpenRequestsAsync(id, ct))
            throw new ConflictException("Майстер має відкриті заявки",
                "Перш ніж деактивувати майстра, перепризначте його відкриті заявки.");

        technician.FullName = dto.FullName.Trim();
        technician.Phone = dto.Phone;
        technician.Specialization = dto.Specialization.Trim();
        technician.IsActive = dto.IsActive;
        technician.UserId = dto.UserId;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var technician = await db.Technicians.FindAsync([id], ct);
        if (technician is null)
            return false;

        // Закриті заявки отримають TechnicianId = NULL (FK SetNull), а відкриті втратили б виконавця.
        if (await HasOpenRequestsAsync(id, ct))
            throw new ConflictException("Майстер має відкриті заявки",
                $"Майстра Id={id} не можна видалити, поки за ним є призначені або активні заявки.");

        db.Technicians.Remove(technician);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<TechnicianOwnedResource?> FindOwnerAsync(int id, CancellationToken ct)
        => db.Technicians.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TechnicianOwnedResource(t.UserId))
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ScheduleItemDto>> GetScheduleAsync(
        int id, DateOnly from, DateOnly to, CancellationToken ct)
        => await db.ServiceRequests.AsNoTracking()
            .Where(r => r.TechnicianId == id && r.ScheduledDate >= from && r.ScheduledDate <= to
                        && r.Status != RequestStatus.Cancelled)
            .OrderBy(r => r.ScheduledDate).ThenBy(r => r.SlotStart)
            .Select(r => new ScheduleItemDto(
                r.Id, r.ScheduledDate, r.SlotStart, r.SlotEnd, r.Status, r.Priority, r.Client.FullName,
                r.Address.City + ", " + r.Address.Street + " " + r.Address.Building))
            .ToListAsync(ct);

    private Task<bool> HasOpenRequestsAsync(int id, CancellationToken ct)
        => db.ServiceRequests.AnyAsync(r => r.TechnicianId == id && OpenStatuses.Contains(r.Status), ct);

    private async Task EnsureUniqueAsync(string phone, string? userId, int? exceptId, CancellationToken ct)
    {
        if (await db.Technicians.AnyAsync(t => t.Phone == phone && t.Id != exceptId, ct))
            throw new ConflictException("Такий майстер уже існує", $"Майстер із телефоном {phone} уже зареєстрований.");

        if (userId is not null && await db.Technicians.AnyAsync(t => t.UserId == userId && t.Id != exceptId, ct))
            throw new ConflictException("Обліковий запис уже прив'язано", "Цей користувач уже прив'язаний до іншого майстра.");
    }
}
