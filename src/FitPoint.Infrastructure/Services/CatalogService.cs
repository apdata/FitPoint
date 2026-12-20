using System.Text.Json;
using FitPoint.Application.Common;
using FitPoint.Application.Features.Catalogs;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Catalogs;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class CatalogService(
    FitPointDbContext db,
    SchemaStore schemas,
    SchemaDownloader downloader,
    FimPortalClient portal,
    IEnumerable<IPayloadSchemaValidator> validators,
    TimeProvider clock,
    ILogger<CatalogService> logger) : ICatalogService
{
    public async Task<IReadOnlyList<LocalSchemaDto>> ListSchemasAsync(CancellationToken ct)
    {
        List<LocalSchema> stored = await db.LocalSchemas.AsNoTracking().OrderBy(s => s.Name).ToListAsync(ct);
        CodeListLookup lookup = await LoadLookupAsync(ct);
        return [.. stored.Select(s => ToDto(s, lookup))];
    }

    public async Task<Result<LocalSchemaDto>> SaveSchemaAsync(SaveLocalSchemaRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Format))
        {
            return ValidationErrors.Field("format", "Unbekanntes Format.");
        }

        string? uri = string.IsNullOrWhiteSpace(request.SchemaUri) ? null : request.SchemaUri.Trim();
        string? content = string.IsNullOrWhiteSpace(request.Content) ? null : request.Content;
        if (content is not null)
        {
            if (FindSchemaError(request.Format, content) is { } error)
            {
                return ValidationErrors.Field("content", error);
            }

            if (uri is null && request.Format == PayloadFormat.Json)
            {
                using PayloadSchema parsed = PayloadSchema.Parse(content);
                uri = parsed.Id;
            }
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out _) || uri.Length > 1000)
        {
            return ValidationErrors.Field("schemaUri", "Bitte die Adresse (URI) angeben, unter der Nachrichten das Schema nennen.");
        }

        if (content is null)
        {
            try
            {
                content = await downloader.GetAsync(uri, ct, refresh: true);
            }
            catch (SchemaDownloadException ex)
            {
                logger.LogWarning(ex, "Schema {SchemaUri} nicht ladbar", uri);
                return Error.Unprocessable("schema-download-failed", ex.Message);
            }

            if (FindSchemaError(request.Format, content) is { } error)
            {
                return Error.Unprocessable("schema-invalid", error);
            }
        }

        LocalSchema saved = await schemas.SaveAsync(uri, request.Format, content, SchemaOrigin.Stored, ct);
        logger.LogInformation("Schema {SchemaUri} hinterlegt", uri);
        return ToDto(saved, await LoadLookupAsync(ct));
    }

    public async Task<Error?> DeleteSchemaAsync(Guid id, CancellationToken ct) =>
        await db.LocalSchemas.Where(s => s.Id == id).ExecuteDeleteAsync(ct) == 0 ? SchemaNotFound() : null;

    public async Task<Result<LoadCodeListsResultDto>> LoadCodeListsAsync(Guid schemaId, CancellationToken ct)
    {
        LocalSchema? stored = await db.LocalSchemas.AsNoTracking().FirstOrDefaultAsync(s => s.Id == schemaId, ct);
        if (stored is null)
        {
            return SchemaNotFound();
        }

        if (stored.Format != PayloadFormat.Json)
        {
            return Error.Unprocessable("format-not-supported", "Codelisten lädt FitPoint nur für JSON-Schemas.");
        }

        using PayloadSchema schema = PayloadSchema.Parse(stored.Content);
        CodeListLookup lookup = await LoadLookupAsync(ct);
        IReadOnlyList<string> missing = FindMissing(schema, lookup);
        if (missing.Count == 0)
        {
            return new LoadCodeListsResultDto(0, []);
        }

        int loaded = 0;
        try
        {
            IReadOnlyDictionary<string, Uri> offered = await portal.FindCodeListsAsync(stored.SchemaUri, schema.Title, ct);
            foreach ((string versionUrn, Uri address) in offered)
            {
                // „urn:…:bohrverfahren-erdaufschluss_2022-02-16“: URN und Version
                int separator = versionUrn.LastIndexOf('_');
                string urn = separator < 0 ? versionUrn : versionUrn[..separator];
                if (!missing.Contains(urn, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                ParsedCodeList parsed = GenericodeParser.Parse(await portal.DownloadAsync(address, ct));
                loaded += await SaveCodeListAsync(parsed, address.ToString(), ct) is not null ? 1 : 0;
            }
        }
        catch (Exception ex) when (ex is FimPortalException or FormatException)
        {
            logger.LogWarning(ex, "Codelisten für Schema {SchemaUri} nicht vollständig ladbar", stored.SchemaUri);
            return Error.Unprocessable("code-lists-unavailable", ex.Message);
        }

        logger.LogInformation("{Count} Codelisten für Schema {SchemaUri} geladen", loaded, stored.SchemaUri);
        return new LoadCodeListsResultDto(loaded, FindMissing(schema, await LoadLookupAsync(ct)));
    }

    public async Task<IReadOnlyList<CodeListDto>> ListCodeListsAsync(CancellationToken ct) =>
        await db.CodeLists.AsNoTracking()
            .OrderBy(c => c.Urn).ThenByDescending(c => c.Version)
            .Select(c => new CodeListDto(c.Id, c.Urn, c.Version, c.Name, c.EntryCount, c.SourceUrl, c.LoadedAt))
            .ToListAsync(ct);

    public async Task<Result<CodeListDto>> ImportCodeListAsync(ImportCodeListRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return ValidationErrors.Field("content", "Bitte eine Genericode-Datei wählen.");
        }

        ParsedCodeList parsed;
        try
        {
            parsed = GenericodeParser.Parse(request.Content);
        }
        catch (FormatException ex)
        {
            return ValidationErrors.Field("content", ex.Message);
        }

        return await SaveCodeListAsync(parsed, null, ct) is { } saved
            ? new CodeListDto(saved.Id, saved.Urn, saved.Version, saved.Name, saved.EntryCount, saved.SourceUrl, saved.LoadedAt)
            : Error.Conflict("code-list-exists", "Diese Version der Codeliste ist bereits gespeichert.");
    }

    public async Task<Error?> DeleteCodeListAsync(Guid id, CancellationToken ct) =>
        await db.CodeLists.Where(c => c.Id == id).ExecuteDeleteAsync(ct) == 0
            ? Error.NotFound("code-list-not-found", "Die Codeliste wurde nicht gefunden.")
            : null;

    public async Task<Result<ReadablePayloadDto>> ReadAsync(ReadPayloadRequest request, CancellationToken ct)
    {
        if (request.Format != PayloadFormat.Json)
        {
            return Unreadable("Die lesbare Ansicht gibt es nur für JSON.");
        }

        if (string.IsNullOrWhiteSpace(request.Content) || PayloadSyntax.FindSyntaxError(request.Format, request.Content) is not null)
        {
            return Unreadable("Die Fachdaten sind kein gültiges JSON.");
        }

        if (string.IsNullOrWhiteSpace(request.SchemaUri))
        {
            return Unreadable("Ohne Schema sind die Feldnamen nicht bekannt.");
        }

        LocalSchema stored;
        try
        {
            stored = await schemas.GetAsync(request.SchemaUri.Trim(), PayloadFormat.Json, ct);
        }
        catch (Exception ex) when (ex is SchemaDownloadException or JsonException)
        {
            logger.LogWarning(ex, "Schema {SchemaUri} für die lesbare Ansicht nicht ladbar", request.SchemaUri);
            return Unreadable($"Das Schema ist nicht verfügbar ({ex.Message}). Es lässt sich unter Fachnachrichten, „Schemas und Kataloge“ hinterlegen.");
        }

        using PayloadSchema schema = PayloadSchema.Parse(stored.Content);
        using JsonDocument payload = JsonDocument.Parse(request.Content);
        ReadablePayloadBuilder builder = new(schema, await LoadLookupAsync(ct));
        IReadOnlyList<ReadableNodeDto> nodes = builder.Build(payload.RootElement);
        return new ReadablePayloadDto(stored.Id, null, nodes, builder.Missing);
    }

    private static ReadablePayloadDto Unreadable(string hint) => new(null, hint, [], []);

    private static Error SchemaNotFound() => Error.NotFound("schema-not-found", "Das Schema wurde nicht gefunden.");

    private string? FindSchemaError(PayloadFormat format, string content)
    {
        if (PayloadSyntax.FindSyntaxError(format, content) is { } syntaxError)
        {
            return "Das Schema ist nicht lesbar: " + syntaxError;
        }

        try
        {
            validators.FirstOrDefault(v => v.Format == format)?.CheckSchema(content);
            return null;
        }
        catch (InvalidSchemaException ex)
        {
            return ex.Message;
        }
    }

    private async Task<CodeListLookup> LoadLookupAsync(CancellationToken ct) =>
        new(await db.CodeLists.AsNoTracking().ToListAsync(ct));

    /// <summary>Liefert null, wenn diese Version schon gespeichert ist.</summary>
    private async Task<CodeList?> SaveCodeListAsync(ParsedCodeList parsed, string? sourceUrl, CancellationToken ct)
    {
        if (await db.CodeLists.AnyAsync(c => c.Urn == parsed.Urn && c.Version == parsed.Version, ct))
        {
            return null;
        }

        CodeList list = new()
        {
            Id = Guid.CreateVersion7(),
            Urn = parsed.Urn,
            Version = parsed.Version,
            Name = parsed.Name,
            EntriesJson = JsonSerializer.Serialize(parsed.Entries),
            EntryCount = parsed.Entries.Count,
            SourceUrl = sourceUrl,
            LoadedAt = clock.GetUtcNow(),
        };
        db.CodeLists.Add(list);
        await db.SaveChangesAsync(ct);
        return list;
    }

    private static LocalSchemaDto ToDto(LocalSchema schema, CodeListLookup lookup)
    {
        int count = 0;
        IReadOnlyList<string> missing = [];
        if (schema.Format == PayloadFormat.Json)
        {
            using PayloadSchema parsed = PayloadSchema.Parse(schema.Content);
            count = parsed.FindCodeLists().Select(c => c.Urn).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            missing = FindMissing(parsed, lookup);
        }

        return new LocalSchemaDto(
            schema.Id, schema.SchemaUri, schema.Name, schema.Format, schema.Origin, schema.LoadedAt, count, missing);
    }

    private static IReadOnlyList<string> FindMissing(PayloadSchema schema, CodeListLookup lookup) =>
    [
        .. schema.FindCodeLists()
            .Where(c => lookup.Find(c) is null)
            .Select(c => c.Urn)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.Ordinal),
    ];
}
