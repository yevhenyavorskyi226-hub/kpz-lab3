using Kpz.Lab3.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kpz.Lab3.Api.Data.Configurations;

public sealed class ServiceRequestConfiguration : IEntityTypeConfiguration<ServiceRequest>
{
    public void Configure(EntityTypeBuilder<ServiceRequest> entity)
    {
        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ServiceRequests_Slot", "[SlotEnd] > [SlotStart]");
            t.HasCheckConstraint("CK_ServiceRequests_TotalAmount", "[TotalAmount] >= 0");
        });

        entity.HasKey(x => x.Id);
        entity.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(x => x.TotalAmount).HasPrecision(18, 2);

        // Статус зберігається рядком, щоб у БД було видно "Completed", а не 3.
        entity.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Без HasDefaultValue: для enum значення Low (0) EF вважав би "незаданим"
        // і підставляв би дефолт БД. Дефолт для наявних рядків задано в міграції.
        entity.Property(x => x.Priority)
            .HasConversion<string>()
            .HasMaxLength(10);

        entity.Property(x => x.Version).IsRowVersion();

        // Диспетчер фільтрує заявки за статусом і датою.
        entity.HasIndex(x => new { x.Status, x.ScheduledDate });

        // Черга диспетчера: відкриті заявки, найтерміновіші першими.
        entity.HasIndex(x => new { x.Status, x.Priority });

        // Сортування черги за замовчуванням (дата й початок вікна): ORDER BY ... OFFSET/FETCH
        // читає лише потрібну сторінку індексу замість сортування всієї таблиці.
        entity.HasIndex(x => new { x.ScheduledDate, x.SlotStart });

        // Календар майстра, фільтр заявок за майстром і перевірка перетину вікон.
        // Починається з TechnicianId, тому замінює окремий індекс зовнішнього ключа.
        entity.HasIndex(x => new { x.TechnicianId, x.ScheduledDate });

        // Заявки — історія роботи сервісу: клієнта з заявками видаляти не можна.
        // Restrict також потрібен, бо Client → Addresses уже каскадний, а SQL Server
        // не дозволяє двох каскадних шляхів до однієї таблиці.
        entity.HasOne(x => x.Client)
            .WithMany(x => x.Requests)
            .HasForeignKey(x => x.ClientId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.Address)
            .WithMany(x => x.Requests)
            .HasForeignKey(x => x.AddressId)
            .OnDelete(DeleteBehavior.Restrict);

        // Звільнений майстер не повинен видаляти заявки: вони повертаються в стан "без майстра".
        entity.HasOne(x => x.Technician)
            .WithMany(x => x.Requests)
            .HasForeignKey(x => x.TechnicianId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
