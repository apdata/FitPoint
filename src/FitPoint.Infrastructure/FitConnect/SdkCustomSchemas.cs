using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>
/// Stellt hinterlegte JSON-Schemas als Dateien bereit, denn das SDK liest sie beim Aufbau aus dem Dateisystem.
/// So hängt die Prüfung beim Senden und Empfangen nicht von der Schema-Adresse ab.
/// </summary>
internal sealed class SdkCustomSchemas(IServiceScopeFactory scopes, FitConnectStorageOptions storage)
{
    /// <summary>Kennzeichnet den Stand der Schemas; ändert er sich, braucht das SDK einen neuen Container.</summary>
    public string GetFingerprint()
    {
        using IServiceScope scope = scopes.CreateScope();
        var current = Stored(scope).Select(s => new { s.Id, s.LoadedAt }).ToList();
        return string.Join(',', current.Select(s => $"{s.Id:N}{s.LoadedAt.UtcTicks}"));
    }

    /// <summary>Schreibt die Schemas und liefert je Adresse den Dateipfad.</summary>
    public Dictionary<string, string> WriteFiles()
    {
        Directory.CreateDirectory(storage.SchemasDirectory);
        using IServiceScope scope = scopes.CreateScope();
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        foreach (var schema in Stored(scope).Select(s => new { s.Id, s.SchemaUri, s.Content }).ToList())
        {
            string path = Path.Combine(storage.SchemasDirectory, $"{schema.Id:N}.json");
            File.WriteAllText(path, schema.Content);
            result[schema.SchemaUri] = path;
        }

        return result;
    }

    private static IQueryable<Domain.Entities.LocalSchema> Stored(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<FitPointDbContext>().LocalSchemas.AsNoTracking()
            .Where(s => s.Origin == SchemaOrigin.Stored && s.Format == PayloadFormat.Json)
            .OrderBy(s => s.Id);
}
