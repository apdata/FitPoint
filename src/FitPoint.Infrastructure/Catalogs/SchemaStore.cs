using FitPoint.Application.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>Liefert Schemas: lokal gespeichert, vom Nachrichtentyp oder von der Adresse. Geladene bleiben gespeichert.</summary>
internal sealed class SchemaStore(FitPointDbContext db, SchemaDownloader downloader, TimeProvider clock)
{
    /// <exception cref="SchemaDownloadException">Das Schema ist nicht ladbar.</exception>
    public async Task<LocalSchema> GetAsync(string schemaUri, PayloadFormat format, CancellationToken ct)
    {
        if (await db.LocalSchemas.AsNoTracking().FirstOrDefaultAsync(s => s.SchemaUri == schemaUri, ct) is { } local)
        {
            return local;
        }

        string content = await db.MessageTypes
            .Where(t => t.SchemaUri == schemaUri && t.SchemaContent != null)
            .Select(t => t.SchemaContent)
            .FirstOrDefaultAsync(ct) ?? await downloader.GetAsync(schemaUri, ct);
        if (PayloadSyntax.FindSyntaxError(format, content) is { } error)
        {
            throw new SchemaDownloadException("Das Schema ist nicht lesbar: " + error);
        }

        return await SaveAsync(schemaUri, format, content, SchemaOrigin.Cached, ct);
    }

    /// <summary>Speichert oder ersetzt das Schema unter seiner Adresse.</summary>
    public async Task<LocalSchema> SaveAsync(
        string schemaUri, PayloadFormat format, string content, SchemaOrigin origin, CancellationToken ct)
    {
        LocalSchema? schema = await db.LocalSchemas.FirstOrDefaultAsync(s => s.SchemaUri == schemaUri, ct);
        if (schema is null)
        {
            schema = new LocalSchema { Id = Guid.CreateVersion7(), SchemaUri = schemaUri, Name = schemaUri, Content = content };
            db.LocalSchemas.Add(schema);
        }

        schema.Name = ReadName(format, content) ?? schemaUri;
        schema.Format = format;
        schema.Content = content;
        schema.Origin = origin;
        schema.LoadedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return schema;
    }

    private static string? ReadName(PayloadFormat format, string content)
    {
        if (format != PayloadFormat.Json)
        {
            return null;
        }

        using PayloadSchema schema = PayloadSchema.Parse(content);
        string? title = string.IsNullOrWhiteSpace(schema.Title) ? null : schema.Title.Trim();
        return title?.Length > 500 ? title[..500] : title;
    }
}
