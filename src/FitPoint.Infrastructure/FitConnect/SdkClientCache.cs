using System.Security.Cryptography;
using System.Text;
using Fitko.FitConnect.Client.Client;
using Fitko.FitConnect.Client.Config;
using Fitko.FitConnect.Client.DependencyInjection;
using FitPoint.Application.Features.FitConnect;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SdkEnvironment = FitPoint.Domain.Enums.FitConnectEnvironment;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>
/// Hält je Zustellpunkt einen eigenen SDK-Container, denn eine SDK-Instanz ist an genau eine Destination gebunden.
/// Ändern sich Zugangsdaten, Schlüssel oder hinterlegte Schemas, wird der Container neu aufgebaut.
/// </summary>
internal sealed class SdkClientCache(
    ILoggerFactory loggerFactory, FitConnectStorageOptions storage, SdkCustomSchemas schemas) : IAsyncDisposable
{
    private readonly Dictionary<Guid, Entry> _entries = [];
    private readonly Lock _lock = new();

    public IFitConnectClient Get(FitConnectConnection connection)
    {
        string fingerprint = Fingerprint(connection) + schemas.GetFingerprint();
        Entry? stale = null;
        IFitConnectClient client;

        lock (_lock)
        {
            if (_entries.TryGetValue(connection.DeliveryPointId, out Entry? existing) && existing.Fingerprint == fingerprint)
            {
                return existing.Client;
            }

            stale = existing;
            ServiceProvider provider = Build(connection);
            client = provider.GetRequiredService<IFitConnectClient>();
            _entries[connection.DeliveryPointId] = new Entry(fingerprint, provider, client);
        }

        if (stale is not null)
        {
            _ = stale.Provider.DisposeAsync().AsTask();
        }

        return client;
    }

    public async ValueTask DisposeAsync()
    {
        List<Entry> entries;
        lock (_lock)
        {
            entries = [.. _entries.Values];
            _entries.Clear();
        }

        foreach (Entry entry in entries)
        {
            await entry.Provider.DisposeAsync();
        }
    }

    private ServiceProvider Build(FitConnectConnection connection)
    {
        ServiceCollection services = new();
        services.AddSingleton(loggerFactory);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddFitConnect(config =>
        {
            config.EnvironmentTag = connection.Environment switch
            {
                SdkEnvironment.Test => "TEST",
                SdkEnvironment.Stage => "STAGE",
                SdkEnvironment.Prod => "PROD",
                _ => throw new FitConnectGatewayException($"Unbekannte Umgebung {connection.Environment}."),
            };
            config.Client = new ClientConfig
            {
                ClientId = connection.ClientId,
                ClientSecret = connection.ClientSecret,
                DestinationId = connection.DestinationId, // Guid.Empty bei reiner Verwaltung
                DecryptionKeys = [.. connection.DecryptionKeys],
                SignatureKey = connection.SignatureKey!,

                // Kein Host-Start: die Prüfung übernimmt der Verbindungstest.
                VerifyDestinationOnStartup = false,
            };
            config.Validation ??= new Fitko.FitConnect.Client.Config.Validation();
            config.Validation.CustomSchemas = schemas.WriteFiles();
            config.Attachments ??= new Attachments();
            config.Attachments.BaseDirectory = Path.Combine(storage.AttachmentsDirectory, connection.DeliveryPointId.ToString());
        });
        return services.BuildServiceProvider();
    }

    private static string Fingerprint(FitConnectConnection c)
    {
        StringBuilder text = new();
        text.AppendJoin('\n', c.Environment, c.ClientId, c.ClientSecret, c.DestinationId, c.SignatureKey ?? string.Empty);
        foreach (string key in c.DecryptionKeys)
        {
            text.Append('\n').Append(key);
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    private sealed record Entry(string Fingerprint, ServiceProvider Provider, IFitConnectClient Client);
}
