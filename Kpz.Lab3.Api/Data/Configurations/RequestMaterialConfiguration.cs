using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class RequestMaterialConfiguration : IEntityTypeConfiguration<RequestMaterial>
{
    public void Configure(EntityTypeBuilder<RequestMaterial> entity)
    {
        entity.ToTable(t => t.HasCheckConstraint("CK_RequestMaterials_Quantity", "[Quantity] > 0"));

        // Складений ключ: один матеріал записується в заявку один раз, кількість — у Quantity.
        entity.HasKey(x => new { x.RequestId, x.MaterialId });
        entity.Property(x => x.UnitPrice).HasPrecision(18, 2);

        entity.HasOne(x => x.Request)
            .WithMany(x => x.Materials)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // Матеріал, який уже використовували в заявках, видаляти не можна.
        entity.HasOne(x => x.Material)
            .WithMany(x => x.UsedIn)
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
