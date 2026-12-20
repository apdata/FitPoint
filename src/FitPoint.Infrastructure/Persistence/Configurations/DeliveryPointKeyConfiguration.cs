using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryPointKeyConfiguration : IEntityTypeConfiguration<DeliveryPointKey>
{
    public void Configure(EntityTypeBuilder<DeliveryPointKey> builder)
    {
        builder.ToTable("DeliveryPointKeys");
        builder.Property(k => k.KeyId).HasMaxLength(200);
        builder.HasIndex(k => new { k.DeliveryPointId, k.KeyId }).IsUnique();
        builder.HasOne<DeliveryPoint>()
            .WithMany(d => d.Keys)
            .HasForeignKey(k => k.DeliveryPointId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
