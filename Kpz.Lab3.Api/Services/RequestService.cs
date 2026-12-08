using Kpz.Lab3.Api.Auth;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Services;

public interface IRequestService
{
    /// <summary>Сторінка заявок; якщо technicianUserId задано — лише заявки майстра з цим id користувача Keycloak.</summary>
    Task<PagedResult<RequestListItemDto>> GetPageAsync(RequestQuery query, string? technicianUserId, CancellationToken ct);
    Task<RequestDto?> GetByIdAsync(int id, CancellationToken ct);

    /// <summary>Призначений майстер для ресурсної авторизації; null — заявки не існує.</summary>
    Task<TechnicianOwnedResource?> FindOwnerAsync(int id, CancellationToken ct);

    Task<RequestDto> CreateAsync(CreateRequestDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateRequestDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
    Task<bool> AssignAsync(int id, int? technicianId, CancellationToken ct);
    Task<bool> ChangeStatusAsync(int id, RequestStatus status, CancellationToken ct);
    Task<WorkItemDto?> AddWorkItemAsync(int id, CreateWorkItemDto dto, CancellationToken ct);

    /// <summary>False — заявки або матеріалу не існує.</summary>
    Task<bool> SetMaterialAsync(int id, int materialId, int quantity, CancellationToken ct);
}

public sealed class RequestService(KpzDbContext db, ILogger<RequestService> logger) : IRequestService
{
    public Task<PagedResult<RequestListItemDto>> GetPageAsync(
        RequestQuery q, string? technicianUserId, CancellationToken ct)
    {
        // Лише читання: без трекінгу змін, а замість Include — проєкція в DTO,
        // тож SQL вибирає тільки потрібні стовпці (без Description, Version тощо).
        var query = db.ServiceRequests.AsNoTracking();

        if (technicianUserId is not null)
            query = query.Where(r => r.Technician != null && r.Technician.UserId == technicianUserId);
        if (q.Status is { } status)
            query = query.Where(r => r.Status == status);
        if (q.Priority is { } priority)
            query = query.Where(r => r.Priority == priority);
        if (q.TechnicianId is { } technicianId)
            query = query.Where(r => r.TechnicianId == technicianId);
        if (q.ClientId is { } clientId)
            query = query.Where(r => r.ClientId == clientId);
        if (q.From is { } from)
            query = query.Where(r => r.ScheduledDate >= from);
        if (q.To is { } to)
            query = query.Where(r => r.ScheduledDate <= to);
        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(r => r.Description.Contains(q.Search));

        // За замовчуванням — найновіші виїзди першими. Усі ключі мають один напрям,
        // щоб SQL Server читав індекс (ScheduledDate, SlotStart) без окремого сортування.
        var direction = q.SortBy is null ? SortDirection.Desc : q.SortDir;
        var sorted = q.SortBy?.ToLowerInvariant() switch
        {
            "id" => query.OrderBy(r => r.Id, direction),
            "priority" => query.OrderBy(r => r.Priority, direction).ThenBy(r => r.Id),
            "createdat" => query.OrderBy(r => r.CreatedAt, direction).ThenBy(r => r.Id),
            "totalamount" => query.OrderBy(r => r.TotalAmount, direction).ThenBy(r => r.Id),
            _ => query.OrderBy(r => r.ScheduledDate, direction).ThenBy(r => r.SlotStart, direction).ThenBy(r => r.Id, direction),
        };

        return sorted.Select(Mapping.RequestListItem).ToPagedResultAsync(q, ct);
    }

    public Task<RequestDto?> GetByIdAsync(int id, CancellationToken ct)
        => db.ServiceRequests.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(Mapping.RequestDetails)
            .FirstOrDefaultAsync(ct);

    public Task<TechnicianOwnedResource?> FindOwnerAsync(int id, CancellationToken ct)
        => db.ServiceRequests.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new TechnicianOwnedResource(r.Technician != null ? r.Technician.UserId : null))
            .FirstOrDefaultAsync(ct);

    public async Task<RequestDto> CreateAsync(CreateRequestDto dto, CancellationToken ct)
    {
        var address = await db.Addresses.AsNoTracking().FirstOrDefaultAsync(a => a.Id == dto.AddressId, ct);
        if (!await db.Clients.AnyAsync(c => c.Id == dto.ClientId, ct))
            throw new BusinessRuleException("Клієнта не існує", $"Клієнта Id={dto.ClientId} не знайдено.");
        if (address is null || address.ClientId != dto.ClientId)
            throw new BusinessRuleException("Адреса не належить клієнту",
                $"Адреса Id={dto.AddressId} не належить клієнту Id={dto.ClientId}.");

        if (dto.TechnicianId is { } technicianId)
        {
            await EnsureTechnicianIsActiveAsync(technicianId, ct);
            await EnsureSlotIsFreeAsync(technicianId, dto.ScheduledDate, dto.SlotStart, dto.SlotEnd, exceptRequestId: null, ct);
        }

        var request = new ServiceRequest
        {
            ClientId = dto.ClientId,
            AddressId = dto.AddressId,
            TechnicianId = dto.TechnicianId,
            Description = dto.Description.Trim(),
            ScheduledDate = dto.ScheduledDate,
            SlotStart = dto.SlotStart,
            SlotEnd = dto.SlotEnd,
            Priority = dto.Priority,
            Status = dto.TechnicianId is null ? RequestStatus.New : RequestStatus.Assigned,
        };

        db.ServiceRequests.Add(request);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Створено заявку {RequestId} для клієнта {ClientId}", request.Id, request.ClientId);

        return (await GetByIdAsync(request.Id, ct))!;
    }

    public async Task<bool> UpdateAsync(int id, UpdateRequestDto dto, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        if (request is null)
            return false;

        EnsureNotClosed(request);
        if (request.TechnicianId is { } technicianId)
            await EnsureSlotIsFreeAsync(technicianId, dto.ScheduledDate, dto.SlotStart, dto.SlotEnd, id, ct);

        request.Description = dto.Description.Trim();
        request.ScheduledDate = dto.ScheduledDate;
        request.SlotStart = dto.SlotStart;
        request.SlotEnd = dto.SlotEnd;
        request.Priority = dto.Priority;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        if (request is null)
            return false;

        // Виконані й активні заявки — історія сервісу та підстава для оплати; їх лише скасовують.
        if (request.Status is not (RequestStatus.New or RequestStatus.Cancelled))
            throw new ConflictException("Заявку не можна видалити",
                $"Видаляти можна лише нові або скасовані заявки; поточний статус — {request.Status}.");

        db.ServiceRequests.Remove(request);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> AssignAsync(int id, int? technicianId, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        if (request is null)
            return false;

        if (request.Status is not (RequestStatus.New or RequestStatus.Assigned))
            throw new ConflictException("Майстра не можна змінити",
                $"Майстра призначають лише для нових або призначених заявок; поточний статус — {request.Status}.");

        if (request.TechnicianId == technicianId)
            return true; // повторний PUT нічого не змінює

        if (technicianId is { } newTechnicianId)
        {
            await EnsureTechnicianIsActiveAsync(newTechnicianId, ct);
            await EnsureSlotIsFreeAsync(newTechnicianId, request.ScheduledDate, request.SlotStart, request.SlotEnd, id, ct);
        }

        request.TechnicianId = technicianId;
        request.Status = technicianId is null ? RequestStatus.New : RequestStatus.Assigned;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ChangeStatusAsync(int id, RequestStatus status, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        if (request is null)
            return false;

        if (request.Status == status)
            return true; // ідемпотентність: повторний запит не змінює стан

        var allowed = (request.Status, status) switch
        {
            (RequestStatus.Assigned, RequestStatus.InProgress) => true,
            (RequestStatus.InProgress, RequestStatus.Completed) => true,
            (RequestStatus.New or RequestStatus.Assigned, RequestStatus.Cancelled) => true,
            _ => false,
        };
        if (!allowed)
            throw new ConflictException("Недопустимий перехід статусу",
                $"Заявку у статусі {request.Status} не можна перевести у статус {status}.");

        if (status == RequestStatus.Completed)
        {
            if (!await db.WorkItems.AnyAsync(w => w.RequestId == id, ct))
                throw new BusinessRuleException("Немає виконаних робіт", "Щоб закрити заявку, додайте хоча б одну виконану роботу.");

            // EF перекладає Sum у COALESCE(SUM(...), 0), тож для порожніх наборів отримуємо 0.
            var works = await db.WorkItems.Where(w => w.RequestId == id).SumAsync(w => w.Price, ct);
            var materials = await db.RequestMaterials.Where(m => m.RequestId == id)
                .SumAsync(m => m.Quantity * m.UnitPrice, ct);
            request.TotalAmount = works + materials;
        }

        request.Status = status;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<WorkItemDto?> AddWorkItemAsync(int id, CreateWorkItemDto dto, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        if (request is null)
            return null;

        EnsureInProgress(request);

        var work = new WorkItem { RequestId = id, Description = dto.Description.Trim(), Price = dto.Price };
        db.WorkItems.Add(work);
        await db.SaveChangesAsync(ct);
        return work.ToDto();
    }

    public async Task<bool> SetMaterialAsync(int id, int materialId, int quantity, CancellationToken ct)
    {
        var request = await db.ServiceRequests.FindAsync([id], ct);
        var material = await db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == materialId, ct);
        if (request is null || material is null)
            return false;

        EnsureInProgress(request);

        var line = await db.RequestMaterials.FindAsync([id, materialId], ct);
        var delta = quantity - (line?.Quantity ?? 0);
        if (delta == 0)
            return true;

        // Списання й запис рядка заявки — одна транзакція. Умова StockQuantity >= delta
        // перевіряється в самому UPDATE, тож два паралельні запити не спишуть більше, ніж є.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var updated = await db.Materials
            .Where(m => m.Id == materialId && m.StockQuantity >= delta)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.StockQuantity, m => m.StockQuantity - delta), ct);
        if (updated == 0)
            throw new ConflictException("Недостатньо матеріалу на складі",
                $"Потрібно ще {delta} {material.Unit} «{material.Name}», на складі — {material.StockQuantity}.");

        if (line is null)
            db.RequestMaterials.Add(new RequestMaterial
            {
                RequestId = id, MaterialId = materialId, Quantity = quantity, UnitPrice = material.UnitPrice,
            });
        else
            line.Quantity = quantity;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private static void EnsureNotClosed(ServiceRequest request)
    {
        if (request.Status is RequestStatus.Completed or RequestStatus.Cancelled)
            throw new ConflictException("Заявку закрито", $"Заявку у статусі {request.Status} змінювати не можна.");
    }

    private static void EnsureInProgress(ServiceRequest request)
    {
        if (request.Status != RequestStatus.InProgress)
            throw new ConflictException("Заявка не в роботі",
                $"Роботи й матеріали фіксуються лише для заявки в статусі InProgress; поточний — {request.Status}.");
    }

    private async Task EnsureTechnicianIsActiveAsync(int technicianId, CancellationToken ct)
    {
        var isActive = await db.Technicians.Where(t => t.Id == technicianId).Select(t => (bool?)t.IsActive).FirstOrDefaultAsync(ct);
        if (isActive is null)
            throw new BusinessRuleException("Майстра не існує", $"Майстра Id={technicianId} не знайдено.");
        if (!isActive.Value)
            throw new BusinessRuleException("Майстер неактивний", $"Майстра Id={technicianId} деактивовано.");
    }

    /// <summary>Майстер не може мати дві відкриті заявки з часовими вікнами, що перетинаються.</summary>
    private async Task EnsureSlotIsFreeAsync(
        int technicianId, DateOnly date, TimeOnly start, TimeOnly end, int? exceptRequestId, CancellationToken ct)
    {
        var overlapping = await db.ServiceRequests.AsNoTracking()
            .Where(r => r.TechnicianId == technicianId && r.ScheduledDate == date && r.Id != exceptRequestId
                        && (r.Status == RequestStatus.Assigned || r.Status == RequestStatus.InProgress)
                        && r.SlotStart < end && start < r.SlotEnd)
            .Select(r => new { r.Id, r.SlotStart, r.SlotEnd })
            .FirstOrDefaultAsync(ct);

        if (overlapping is not null)
            throw new ConflictException("Майстер зайнятий",
                $"Майстер Id={technicianId} {date:dd.MM.yyyy} уже має заявку Id={overlapping.Id} " +
                $"на {overlapping.SlotStart:HH\\:mm}–{overlapping.SlotEnd:HH\\:mm}.");
    }
}
