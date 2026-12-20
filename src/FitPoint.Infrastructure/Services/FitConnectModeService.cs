using FitPoint.Application.Features.Settings;
using FitPoint.Application.Features.System;
using FitPoint.Domain.Enums;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitPoint.Infrastructure.Services;

/// <summary>Hält den Betriebsmodus und übernimmt beim Start die gespeicherte Auswahl.</summary>
internal sealed class FitConnectModeService(
    ISettingsStore store,
    IOptions<FitConnectOptions> options,
    ILogger<FitConnectModeService> logger) : IFitConnectModeService, IHostedService
{
    private volatile FitConnectMode _current = options.Value.Mode;

    public FitConnectMode Current => _current;

    public async Task SetAsync(FitConnectMode mode, CancellationToken ct)
    {
        LocalSettings settings = await store.LoadAsync(ct);
        await store.SaveAsync(settings with { FitConnectMode = mode }, ct);
        _current = mode;
        logger.LogInformation("FIT-Connect-Modus auf {Mode} umgestellt", mode);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        LocalSettings settings = await store.LoadAsync(cancellationToken);
        _current = settings.FitConnectMode ?? options.Value.Mode;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
