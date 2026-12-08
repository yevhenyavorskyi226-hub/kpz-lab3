using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> entity)
    {
        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Materials_StockQuantity", "[StockQuantity] >= 0");
            t.HasCheckConstraint("CK_Materials_UnitPrice", "[UnitPrice] >= 0");
        });

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Code).HasMaxLength(20).IsRequired();
        entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
        entity.Property(x => x.Unit).HasMaxLength(10).IsRequired();
        entity.Property(x => x.UnitPrice).HasPrecision(18, 2);

        // Артикул однозначно визначає матеріал.
        entity.HasIndex(x => x.Code).IsUnique();

        entity.HasData(ReferenceData.Materials);
    }
}
