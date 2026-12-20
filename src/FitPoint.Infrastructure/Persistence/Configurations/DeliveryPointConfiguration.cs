using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class DeliveryPointConfiguration : IEntityTypeConfiguration<DeliveryPoint>
{
    public void Configure(EntityTypeBuilder<DeliveryPoint> builder)
    {
        builder.ToTable("DeliveryPoints");
        builder.Property(d => d.Name).HasMaxLength(200);
        builder.Property(d => d.LastSyncError).HasMaxLength(2000);
        builder.HasIndex(d => d.DestinationId).IsUnique();
        builder.HasOne(d => d.Credential)
            .WithMany()
            .HasForeignKey(d => d.CredentialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
