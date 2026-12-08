using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class WorkItemConfiguration : IEntityTypeConfiguration<WorkItem>
{
    public void Configure(EntityTypeBuilder<WorkItem> entity)
    {
        entity.ToTable(t => t.HasCheckConstraint("CK_WorkItems_Price", "[Price] >= 0"));

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Description).HasMaxLength(300).IsRequired();
        entity.Property(x => x.Price).HasPrecision(18, 2);

        // Виконана робота існує лише в межах заявки.
        entity.HasOne(x => x.Request)
            .WithMany(x => x.WorkItems)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
