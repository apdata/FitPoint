using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("Messages");
        builder.Property(m => m.Subject).HasMaxLength(500);
        builder.Property(m => m.MessageType).HasMaxLength(500);
        builder.Property(m => m.ServiceName).HasMaxLength(500);
        builder.Property(m => m.Region).HasMaxLength(200);
        builder.Property(m => m.LastError).HasMaxLength(2000);
        builder.Property(m => m.ReceiveReport).HasMaxLength(8000);

        // Duplikatschutz: eine Submission je Zustellpunkt und Richtung nur einmal.
        builder.HasIndex(m => new { m.DeliveryPointId, m.Direction, m.SubmissionId }).IsUnique();
        builder.HasIndex(m => new { m.Direction, m.Status });
        builder.HasIndex(m => m.CreatedAt);
        builder.HasIndex(m => m.CaseId);
        builder.HasOne<Message>()
            .WithMany()
            .HasForeignKey(m => m.ReplyToMessageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(m => m.DeliveryPoint)
            .WithMany()
            .HasForeignKey(m => m.DeliveryPointId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
