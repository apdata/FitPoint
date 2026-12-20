namespace FitPoint.Domain.Entities;

/// <summary>Codeliste in einer festen Version, z. B. aus dem FIM-Portal.</summary>
public sealed class CodeList
{
    public Guid Id { get; init; }

    /// <summary>URN ohne Version, z. B. <c>urn:de:fim:codeliste:bohrverfahren-erdaufschluss</c>.</summary>
    public required string Urn { get; init; }

    public required string Version { get; init; }

    public string? Name { get; init; }

    /// <summary>Werte und Klartexte als JSON-Objekt.</summary>
    public required string EntriesJson { get; init; }

    public int EntryCount { get; init; }

    /// <summary>Adresse, von der die Liste stammt; null bei einer importierten Datei.</summary>
    public string? SourceUrl { get; init; }

    public DateTimeOffset LoadedAt { get; init; }
}
