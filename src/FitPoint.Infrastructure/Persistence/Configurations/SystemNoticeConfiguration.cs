using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class SystemNoticeConfiguration : IEntityTypeConfiguration<SystemNotice>
{
    public void Configure(EntityTypeBuilder<SystemNotice> builder)
    {
        builder.ToTable("SystemNotices");
        builder.Property(n => n.Text).HasMaxLength(2000);
        builder.HasIndex(n => n.CreatedAt);
    }
}
