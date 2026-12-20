using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class MessageTypeConfiguration : IEntityTypeConfiguration<MessageType>
{
    public void Configure(EntityTypeBuilder<MessageType> builder)
    {
        builder.ToTable("MessageTypes");
        builder.Property(t => t.Name).HasMaxLength(200);
        builder.Property(t => t.ServiceIdentifier).HasMaxLength(500);
        builder.Property(t => t.ServiceName).HasMaxLength(500);
        builder.Property(t => t.SchemaUri).HasMaxLength(1000);
        builder.Property(t => t.Description).HasMaxLength(2000);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}

internal sealed class BusinessMessageConfiguration : IEntityTypeConfiguration<BusinessMessage>
{
    public void Configure(EntityTypeBuilder<BusinessMessage> builder)
    {
        builder.ToTable("BusinessMessages");
        builder.Property(m => m.Name).HasMaxLength(200);
        builder.Property(m => m.OriginalFileName).HasMaxLength(260);
        builder.HasIndex(m => m.Name);
        builder.HasOne(m => m.MessageType)
            .WithMany()
            .HasForeignKey(m => m.MessageTypeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
