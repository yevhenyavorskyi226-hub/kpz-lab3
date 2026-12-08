using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class TechnicianConfiguration : IEntityTypeConfiguration<Technician>
{
    public void Configure(EntityTypeBuilder<Technician> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        entity.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        entity.Property(x => x.Specialization).HasMaxLength(100).IsRequired();
        entity.HasIndex(x => x.Phone).IsUnique();
        entity.Property(x => x.UserId).HasMaxLength(64);
        entity.HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");

        // Сталий довідник майстрів — потрапляє в БД разом із міграцією.
        entity.HasData(ReferenceData.Technicians);
    }
}
