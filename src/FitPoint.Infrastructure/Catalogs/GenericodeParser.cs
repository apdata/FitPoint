using System.Xml;
using System.Xml.Linq;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>Codeliste aus einer Genericode-Datei.</summary>
internal sealed record ParsedCodeList(string Urn, string Version, string? Name, IReadOnlyDictionary<string, string> Entries);

/// <summary>Liest Genericode 1.0. Die erste Schlüsselspalte liefert den Wert, die nächste Spalte den Klartext.</summary>
internal static class GenericodeParser
{
    /// <exception cref="FormatException">Keine lesbare Codeliste.</exception>
    public static ParsedCodeList Parse(string xml)
    {
        XElement root;
        try
        {
            using StringReader text = new(xml);
            using XmlReader reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            root = XElement.Load(reader);
        }
        catch (XmlException ex)
        {
            throw new FormatException("Die Datei ist kein lesbares XML.", ex);
        }

        // Die Elemente unter der Wurzel kommen mit und ohne Namensraum vor, deshalb zählt nur der lokale Name.
        XElement? identification = Child(root, "Identification");
        string? urn = Text(identification, "CanonicalUri");
        string? version = Text(identification, "Version");
        if (root.Name.LocalName != "CodeList" || urn is null || version is null)
        {
            throw new FormatException("Die Datei ist keine Genericode-Codeliste mit Kennung und Version.");
        }

        List<string> columns = [.. Descendants(root, "Column").Select(c => (string?)c.Attribute("Id") ?? string.Empty)];
        string? codeColumn = Descendants(root, "Key")
            .SelectMany(k => Descendants(k, "ColumnRef"))
            .Select(r => (string?)r.Attribute("Ref"))
            .FirstOrDefault(r => r is not null && columns.Contains(r)) ?? columns.FirstOrDefault();
        string? textColumn = columns.FirstOrDefault(c => c != codeColumn);
        if (codeColumn is null || textColumn is null)
        {
            throw new FormatException("Die Codeliste hat keine Spalten für Wert und Klartext.");
        }

        Dictionary<string, string> entries = new(StringComparer.Ordinal);
        foreach (XElement row in Descendants(root, "Row"))
        {
            Dictionary<string, string> values = ReadRow(row, columns);
            if (values.TryGetValue(codeColumn, out string? code) && values.TryGetValue(textColumn, out string? label))
            {
                entries.TryAdd(code, label);
            }
        }

        return entries.Count == 0
            ? throw new FormatException("Die Codeliste enthält keine Werte.")
            : new ParsedCodeList(urn, version, Text(identification, "LongName") ?? Text(identification, "ShortName"), entries);
    }

    /// <summary>Ohne <c>ColumnRef</c> gilt die Spalte nach der vorherigen.</summary>
    private static Dictionary<string, string> ReadRow(XElement row, List<string> columns)
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);
        int position = -1;
        foreach (XElement value in row.Elements().Where(e => e.Name.LocalName == "Value"))
        {
            position = (string?)value.Attribute("ColumnRef") is { } reference ? columns.IndexOf(reference) : position + 1;
            if (position >= 0 && position < columns.Count && Text(value, "SimpleValue") is { } text)
            {
                result[columns[position]] = text;
            }
        }

        return result;
    }

    private static XElement? Child(XElement? parent, string name) => parent?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    private static IEnumerable<XElement> Descendants(XElement parent, string name) =>
        parent.Descendants().Where(e => e.Name.LocalName == name);

    private static string? Text(XElement? parent, string name) =>
        Child(parent, name)?.Value.Trim() is { Length: > 0 } text ? text : null;
}
