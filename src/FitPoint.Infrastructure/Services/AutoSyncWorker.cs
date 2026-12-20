using FitPoint.Application.Features.Settings;
using FitPoint.Application.Features.Sync;
using FitPoint.Application.Interfaces;
using FitPoint.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Automatische Synchronisierung nach den Einstellungen (an/aus, Intervall). Prüft jede Minute, ob ein Abruf fällig ist;
/// Änderungen an den Einstellungen wirken daher ohne Neustart.
/// </summary>
internal sealed partial class AutoSyncWorker(
    IServiceScopeFactory scopeFactory,
    ISettingsStore settingsStore,
    DatabaseLocation database,
    INewMessageNotifier notifier,
    TimeProvider clock,
    ILogger<AutoSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromMinutes(1);

    /// <summary>Der Takt schwankt um Millisekunden; ohne Toleranz verschöbe sich ein fälliger Abruf um einen ganzen Takt.</summary>
    private static readonly TimeSpan Tolerance = Tick / 2;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateTimeOffset? lastRun = null;
        using PeriodicTimer timer = new(Tick, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                LocalSettings settings = await settingsStore.LoadAsync(stoppingToken);
                DateTimeOffset now = clock.GetUtcNow();
                bool due = lastRun is null || now - lastRun >= TimeSpan.FromMinutes(settings.App.SyncIntervalMinutes) - Tolerance;
                if (!settings.App.AutoSyncEnabled || !database.IsReady || !due)
                {
                    continue;
                }

                lastRun = now;
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                SyncResultDto result = await scope.ServiceProvider.GetRequiredService<ISyncService>().SyncAllAsync(stoppingToken);
                LogAutoSync(result.DeliveryPoints.Count, result.DeliveryPoints.Count(r => !r.Success));
                List<DeliveryPointSyncResultDto> received = [.. result.DeliveryPoints.Where(r => r.Received > 0)];
                if (settings.App.NotificationsEnabled && received.Count > 0)
                {
                    notifier.NotifyReceived(received);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Der Hintergrunddienst darf die Anwendung nicht beenden; der nächste Lauf versucht es erneut.
                LogAutoSyncFailed(ex);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Automatische Synchronisierung: {Count} Zustellpunkte, {Failed} mit Fehler")]
    private partial void LogAutoSync(int count, int failed);

    [LoggerMessage(Level = LogLevel.Error, Message = "Automatische Synchronisierung fehlgeschlagen")]
    private partial void LogAutoSyncFailed(Exception ex);
}
