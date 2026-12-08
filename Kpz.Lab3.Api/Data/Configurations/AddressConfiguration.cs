using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.City).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Street).HasMaxLength(150).IsRequired();
        entity.Property(x => x.Building).HasMaxLength(20).IsRequired();
        entity.Property(x => x.Apartment).HasMaxLength(20);

        // Адреса не має сенсу без клієнта, тому видаляється разом із ним.
        entity.HasOne(x => x.Client)
            .WithMany(x => x.Addresses)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
