using System.Text.Json;
using FitPoint.Domain.Entities;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>Findet zu einem Verweis die passende gespeicherte Codeliste.</summary>
internal sealed class CodeListLookup(IEnumerable<CodeList> stored)
{
    private readonly Dictionary<string, List<IReadOnlyDictionary<string, string>>> _lists = stored
        .GroupBy(c => c.Urn, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(
            g => g.Key,
            g => g.OrderByDescending(c => c.Version, StringComparer.Ordinal).Select(Read).ToList(),
            StringComparer.OrdinalIgnoreCase);

    /// <summary>Das Schema nennt keine Version: Es gilt die neueste, die alle erlaubten Werte enthält.</summary>
    public IReadOnlyDictionary<string, string>? Find(CodeListReference reference) =>
        _lists.GetValueOrDefault(reference.Urn)?.Find(entries => reference.AllowedValues.All(entries.ContainsKey));

    private static IReadOnlyDictionary<string, string> Read(CodeList list) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(list.EntriesJson) ?? [];
}
