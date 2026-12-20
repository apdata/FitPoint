using System.Text.Json;
using System.Text.Json.Serialization;
using FitPoint.Application.Features.Settings;
using Microsoft.Extensions.Options;

namespace FitPoint.Infrastructure.Configuration;

/// <summary>Speichert die lokale Konfiguration als JSON-Datei. Schreiben erfolgt atomar über eine Temp-Datei.</summary>
internal sealed class JsonSettingsStore(IOptions<LocalSettingsOptions> options) : ISettingsStore, IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly string filePath = options.Value.FilePath;

    public async Task<LocalSettings> LoadAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (!File.Exists(filePath))
            {
                return LocalSettings.Empty;
            }

            await using FileStream stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<LocalSettings>(stream, SerializerOptions, ct) ?? LocalSettings.Empty;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task SaveAsync(LocalSettings settings, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            string tempPath = filePath + ".tmp";
            await using (FileStream stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, ct);
            }

            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
