using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FitPoint.Infrastructure.Persistence.Configurations;

internal sealed class FitConnectCredentialConfiguration : IEntityTypeConfiguration<FitConnectCredential>
{
    public void Configure(EntityTypeBuilder<FitConnectCredential> builder)
    {
        builder.ToTable("Credentials");
        builder.Property(c => c.Name).HasMaxLength(200);
        builder.Property(c => c.ClientId).HasMaxLength(200);
        builder.HasIndex(c => new { c.Name, c.Environment }).IsUnique();
    }
}
