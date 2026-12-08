using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> entity)
    {
        entity.HasKey(x => x.Id);
        entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        entity.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        entity.Property(x => x.Email).HasMaxLength(256);

        // Телефон — бізнес-ідентифікатор клієнта: диспетчер шукає клієнта саме за ним.
        entity.HasIndex(x => x.Phone).IsUnique();
    }
}
