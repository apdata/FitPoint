using FitPoint.Application.Features.Settings;
using FitPoint.Application.Interfaces;
using Microsoft.Extensions.Hosting;

namespace FitPoint.Api.Logging;

/// <summary>Übernimmt beim Start das gespeicherte Logging-Level.</summary>
internal sealed class LogLevelInitializer(ISettingsStore store, ILogLevelController controller) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        LocalSettings settings = await store.LoadAsync(cancellationToken);
        controller.Apply(settings.App.LogLevel);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
