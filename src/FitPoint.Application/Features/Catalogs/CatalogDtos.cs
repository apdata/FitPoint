using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Catalogs;

/// <param name="CodeListCount">Anzahl der Codelisten, auf die das Schema verweist.</param>
/// <param name="MissingCodeLists">URNs, zu denen keine passende Codeliste gespeichert ist.</param>
public sealed record LocalSchemaDto(
    Guid Id,
    string SchemaUri,
    string Name,
    PayloadFormat Format,
    SchemaOrigin Origin,
    DateTimeOffset LoadedAt,
    int CodeListCount,
    IReadOnlyList<string> MissingCodeLists);

/// <param name="Content">Inhalt einer Datei. Leer: das Schema wird von der Adresse geladen.</param>
/// <param name="SchemaUri">Leer: Bei einem JSON-Schema gilt dessen <c>$id</c>.</param>
public sealed record SaveLocalSchemaRequest(string? SchemaUri, PayloadFormat Format, string? Content);

public sealed record CodeListDto(
    Guid Id, string Urn, string Version, string? Name, int EntryCount, string? SourceUrl, DateTimeOffset LoadedAt);

/// <param name="Content">Genericode-Datei (XML).</param>
public sealed record ImportCodeListRequest(string? Content);

/// <param name="Loaded">Anzahl neu gespeicherter Codelisten.</param>
/// <param name="Missing">URNs, zu denen das FIM-Portal keine passende Liste liefert.</param>
public sealed record LoadCodeListsResultDto(int Loaded, IReadOnlyList<string> Missing);

/// <param name="Content">Fachdaten; sie bleiben im Programm.</param>
public sealed record ReadPayloadRequest(PayloadFormat Format, string? Content, string? SchemaUri);

/// <summary>Fachdaten mit Feldnamen und Katalogwerten im Klartext, nur zur Anzeige.</summary>
/// <param name="SchemaId">Gespeichertes Schema, aus dem die Namen stammen; null ohne Schema.</param>
/// <param name="Hint">Grund, warum es keine oder keine vollständige lesbare Ansicht gibt.</param>
/// <param name="MissingCodeLists">URNs der Codelisten, die für diese Nachricht fehlen.</param>
public sealed record ReadablePayloadDto(
    Guid? SchemaId, string? Hint, IReadOnlyList<ReadableNodeDto> Nodes, IReadOnlyList<string> MissingCodeLists);

/// <param name="Key">Kennung aus den Fachdaten; bei Listeneinträgen die laufende Nummer.</param>
/// <param name="Label">Name aus dem Schema.</param>
/// <param name="Value">Wert wie in den Fachdaten; null bei Gruppen und Listen.</param>
/// <param name="ValueLabel">Klartext zum Wert.</param>
public sealed record ReadableNodeDto(
    string Key, string? Label, string? Value, string? ValueLabel, IReadOnlyList<ReadableNodeDto> Children);
