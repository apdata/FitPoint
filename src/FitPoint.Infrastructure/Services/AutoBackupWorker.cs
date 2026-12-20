using FitPoint.Application.Features.Backups;
using FitPoint.Application.Features.Settings;
using FitPoint.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>Sichert die Datenbank einmal je Kalendertag, wenn das in den Einstellungen aktiviert ist.</summary>
internal sealed partial class AutoBackupWorker(
    IServiceScopeFactory scopeFactory,
    ISettingsStore settingsStore,
    DatabaseLocation database,
    TimeProvider clock,
    ILogger<AutoBackupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(Tick, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunIfDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Der Hintergrunddienst darf die Anwendung nicht beenden; der nächste Lauf versucht es erneut.
                LogAutoBackupFailed(ex);
            }
        }
    }

    private async Task RunIfDueAsync(CancellationToken ct)
    {
        LocalSettings settings = await settingsStore.LoadAsync(ct);
        if (!settings.App.AutoBackupEnabled || !database.IsReady)
        {
            return;
        }

        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        IDatabaseBackupService backups = scope.ServiceProvider.GetRequiredService<IDatabaseBackupService>();
        BackupOverviewDto overview = await backups.ListAsync(ct);
        DateTime today = clock.GetLocalNow().Date;
        if (!overview.Backups.Any(b => b.IsAutomatic && b.CreatedAt.LocalDateTime.Date == today))
        {
            await backups.CreateAsync(automatic: true, ct);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Automatische Sicherung fehlgeschlagen")]
    private partial void LogAutoBackupFailed(Exception ex);
}
