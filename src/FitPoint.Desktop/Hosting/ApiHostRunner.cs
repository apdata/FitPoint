using System.Security.Cryptography;
using FitPoint.Api.Hosting;
using FitPoint.Application.Features.Settings;
using FitPoint.Application.Interfaces;
using FitPoint.Desktop.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace FitPoint.Desktop.Hosting;

/// <summary>Startet und beendet die im Prozess gehostete API.</summary>
internal sealed class ApiHostRunner : IAsyncDisposable
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(10);

    private readonly WebApplication app;

    private ApiHostRunner(WebApplication app, string apiToken)
    {
        this.app = app;
        ApiToken = apiToken;
        BaseAddress = FitPointApiHost.GetBaseAddress(app);
    }

    public string ApiToken { get; }

    public Uri BaseAddress { get; }

    public static async Task<ApiHostRunner> StartAsync(DesktopLaunchSettings launch, INewMessageNotifier notifier)
    {
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        string webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");

        WebApplication app = FitPointApiHost.Build(
            new FitPointApiHostOptions
            {
                ApiToken = token,
                Port = launch.ApiPort,
                EnvironmentName = launch.EnvironmentName,
                StaticFilesPath = launch.DevServerUrl is null ? webRoot : null,
                LogDirectory = launch.LogDirectory,
            },
            services => services
                .AddSingleton<IFileDialogService, WpfFileDialogService>()
                .AddSingleton(notifier));

        await app.StartAsync();
        return new ApiHostRunner(app, token);
    }

    public async Task<AppSettingsDto> LoadSettingsAsync() =>
        (await app.Services.GetRequiredService<ISettingsStore>().LoadAsync(CancellationToken.None)).App;

    public async ValueTask DisposeAsync()
    {
        using CancellationTokenSource timeout = new(ShutdownTimeout);
        await app.StopAsync(timeout.Token);
        await app.DisposeAsync();
    }
}
