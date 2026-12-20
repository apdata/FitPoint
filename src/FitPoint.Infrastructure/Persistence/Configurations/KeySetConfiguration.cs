using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class KeySetConfiguration : IEntityTypeConfiguration<KeySet>
{
    public void Configure(EntityTypeBuilder<KeySet> builder)
    {
        builder.ToTable("KeySets");
        builder.Property(k => k.Name).HasMaxLength(40);
    }
}
