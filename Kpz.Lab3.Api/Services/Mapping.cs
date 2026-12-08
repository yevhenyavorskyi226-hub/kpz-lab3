using System.Linq.Expressions;
using Kpz.Lab3.Api.Contracts;
using Kpz.Lab3.Api.Data.Entities;

namespace Kpz.Lab3.Api.Services;

/// <summary>
/// Ручний мапінг сутність → DTO. Проєкції записано виразами (Expression), тому EF Core
/// перекладає їх у SELECT лише потрібних стовпців, а не завантажує сутності повністю.
/// </summary>
public static class Mapping
{
    public static readonly Expression<Func<Client, ClientListItemDto>> ClientListItem = c =>
        new ClientListItemDto(c.Id, c.FullName, c.Phone, c.Email, c.Addresses.Count, c.Requests.Count);

    public static readonly Expression<Func<Address, AddressDto>> Address = a =>
        new AddressDto(a.Id, a.City, a.Street, a.Building, a.Apartment);

    public static readonly Expression<Func<Technician, TechnicianDto>> Technician = t =>
        new TechnicianDto(t.Id, t.FullName, t.Phone, t.Specialization, t.IsActive, t.UserId != null);

    public static readonly Expression<Func<Material, MaterialDto>> Material = m =>
        new MaterialDto(m.Id, m.Code, m.Name, m.Unit, m.UnitPrice, m.StockQuantity);

    public static readonly Expression<Func<ServiceRequest, RequestListItemDto>> RequestListItem = r =>
        new RequestListItemDto(
            r.Id, r.ScheduledDate, r.SlotStart, r.SlotEnd, r.Status, r.Priority,
            r.Client.FullName,
            r.Address.City + ", " + r.Address.Street + " " + r.Address.Building
                + (r.Address.Apartment != null ? ", кв. " + r.Address.Apartment : ""),
            r.Technician != null ? r.Technician.FullName : null,
            r.TotalAmount);

    public static readonly Expression<Func<ServiceRequest, RequestDto>> RequestDetails = r =>
        new RequestDto(
            r.Id, r.ClientId, r.Client.FullName, r.Client.Phone,
            r.AddressId,
            r.Address.City + ", " + r.Address.Street + " " + r.Address.Building
                + (r.Address.Apartment != null ? ", кв. " + r.Address.Apartment : ""),
            r.TechnicianId, r.Technician != null ? r.Technician.FullName : null,
            r.Description, r.CreatedAt, r.ScheduledDate, r.SlotStart, r.SlotEnd,
            r.Status, r.Priority, r.TotalAmount,
            r.WorkItems.OrderBy(w => w.Id).Select(w => new WorkItemDto(w.Id, w.Description, w.Price)).ToList(),
            r.Materials.OrderBy(m => m.MaterialId)
                .Select(m => new RequestMaterialDto(m.MaterialId, m.Material.Code, m.Material.Name, m.Quantity, m.UnitPrice))
                .ToList());

    public static ClientDto ToDto(this Client c) =>
        new(c.Id, c.FullName, c.Phone, c.Email,
            c.Addresses.OrderBy(a => a.Id).Select(a => a.ToDto()).ToList());

    public static AddressDto ToDto(this Address a) => new(a.Id, a.City, a.Street, a.Building, a.Apartment);

    public static TechnicianDto ToDto(this Technician t) =>
        new(t.Id, t.FullName, t.Phone, t.Specialization, t.IsActive, t.UserId != null);

    public static MaterialDto ToDto(this Material m) =>
        new(m.Id, m.Code, m.Name, m.Unit, m.UnitPrice, m.StockQuantity);

    public static WorkItemDto ToDto(this WorkItem w) => new(w.Id, w.Description, w.Price);
}
