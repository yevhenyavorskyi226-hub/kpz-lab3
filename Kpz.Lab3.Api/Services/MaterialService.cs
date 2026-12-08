using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data;
using Kpz.Lab3.Api.Data.Entities;
using Kpz.Lab3.Api.Errors;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Services;

public interface IMaterialService
{
    Task<PagedResult<MaterialDto>> GetPageAsync(MaterialQuery query, CancellationToken ct);
    Task<MaterialDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<MaterialDto> CreateAsync(CreateMaterialDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateMaterialDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public sealed class MaterialService(KpzDbContext db) : IMaterialService
{
    public Task<PagedResult<MaterialDto>> GetPageAsync(MaterialQuery q, CancellationToken ct)
    {
        var query = db.Materials.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q.Search))
            query = query.Where(m => m.Code.Contains(q.Search) || m.Name.Contains(q.Search));
        if (q.StockBelow is { } limit)
            query = query.Where(m => m.StockQuantity < limit);

        var sorted = q.SortBy?.ToLowerInvariant() switch
        {
            "code" => query.OrderBy(m => m.Code, q.SortDir),
            "name" => query.OrderBy(m => m.Name, q.SortDir).ThenBy(m => m.Id),
            "unitprice" => query.OrderBy(m => m.UnitPrice, q.SortDir).ThenBy(m => m.Id),
            "stockquantity" => query.OrderBy(m => m.StockQuantity, q.SortDir).ThenBy(m => m.Id),
            _ => query.OrderBy(m => m.Id, q.SortDir),
        };

        return sorted.Select(Mapping.Material).ToPagedResultAsync(q, ct);
    }

    public Task<MaterialDto?> GetByIdAsync(int id, CancellationToken ct)
        => db.Materials.AsNoTracking().Where(m => m.Id == id).Select(Mapping.Material).FirstOrDefaultAsync(ct);

    public async Task<MaterialDto> CreateAsync(CreateMaterialDto dto, CancellationToken ct)
    {
        await EnsureCodeIsFreeAsync(dto.Code, exceptId: null, ct);

        var material = new Material
        {
            Code = dto.Code, Name = dto.Name.Trim(), Unit = dto.Unit.Trim(),
            UnitPrice = dto.UnitPrice, StockQuantity = dto.StockQuantity,
        };
        db.Materials.Add(material);
        await db.SaveChangesAsync(ct);
        return material.ToDto();
    }

    public async Task<bool> UpdateAsync(int id, UpdateMaterialDto dto, CancellationToken ct)
    {
        var material = await db.Materials.FindAsync([id], ct);
        if (material is null)
            return false;

        await EnsureCodeIsFreeAsync(dto.Code, exceptId: id, ct);

        material.Code = dto.Code;
        material.Name = dto.Name.Trim();
        material.Unit = dto.Unit.Trim();
        material.UnitPrice = dto.UnitPrice;
        material.StockQuantity = dto.StockQuantity;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var material = await db.Materials.FindAsync([id], ct);
        if (material is null)
            return false;

        if (await db.RequestMaterials.AnyAsync(rm => rm.MaterialId == id, ct))
            throw new ConflictException("Матеріал використано в заявках",
                $"Матеріал {material.Code} уже списували в заявках, тому його не можна видалити.");

        db.Materials.Remove(material);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task EnsureCodeIsFreeAsync(string code, int? exceptId, CancellationToken ct)
    {
        if (await db.Materials.AnyAsync(m => m.Code == code && m.Id != exceptId, ct))
            throw new ConflictException("Такий матеріал уже існує", $"Матеріал з артикулом {code} уже є в каталозі.");
    }
}
