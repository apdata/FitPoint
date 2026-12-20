using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class LocalSchemaConfiguration : IEntityTypeConfiguration<LocalSchema>
{
    public void Configure(EntityTypeBuilder<LocalSchema> builder)
    {
        builder.ToTable("LocalSchemas");
        builder.Property(s => s.SchemaUri).HasMaxLength(1000);
        builder.Property(s => s.Name).HasMaxLength(500);
        builder.HasIndex(s => s.SchemaUri).IsUnique();
    }
}

internal sealed class CodeListConfiguration : IEntityTypeConfiguration<CodeList>
{
    public void Configure(EntityTypeBuilder<CodeList> builder)
    {
        builder.ToTable("CodeLists");
        builder.Property(c => c.Urn).HasMaxLength(500);
        builder.Property(c => c.Version).HasMaxLength(100);
        builder.Property(c => c.Name).HasMaxLength(500);
        builder.Property(c => c.SourceUrl).HasMaxLength(1000);
        builder.HasIndex(c => new { c.Urn, c.Version }).IsUnique();
    }
}
