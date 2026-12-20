using FitPoint.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Persistence;

internal sealed class FitPointDbContext(DbContextOptions<FitPointDbContext> options) : DbContext(options)
{
    public DbSet<FitConnectCredential> Credentials => Set<FitConnectCredential>();

    public DbSet<DeliveryPoint> DeliveryPoints => Set<DeliveryPoint>();

    public DbSet<DeliveryPointKey> DeliveryPointKeys => Set<DeliveryPointKey>();

    public DbSet<KeySet> KeySets => Set<KeySet>();

    public DbSet<MessageDraft> MessageDrafts => Set<MessageDraft>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<SystemNotice> SystemNotices => Set<SystemNotice>();

    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();

    public DbSet<MessageType> MessageTypes => Set<MessageType>();

    public DbSet<BusinessMessage> BusinessMessages => Set<BusinessMessage>();

    public DbSet<LocalSchema> LocalSchemas => Set<LocalSchema>();

    public DbSet<CodeList> CodeLists => Set<CodeList>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FitPointDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite kann DateTimeOffset nicht sortieren; als UTC-Ticks gespeichert bleibt ORDER BY in der Datenbank.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToUtcTicksConverter>();
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
    }
}
