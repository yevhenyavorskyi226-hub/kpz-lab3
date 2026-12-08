using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Data;

public sealed class KpzDbContext(DbContextOptions<KpzDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<RequestMaterial> RequestMaterials => Set<RequestMaterial>();
    public DbSet<WorkItem> WorkItems => Set<WorkItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(KpzDbContext).Assembly);
}
