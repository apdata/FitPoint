using System.Text.Json;
using System.Text.RegularExpressions;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>Verweis eines Feldes auf eine Codeliste.</summary>
/// <param name="AllowedValues">Im Schema erlaubte Werte; leer, wenn das Schema sie nicht einschränkt.</param>
internal sealed record CodeListReference(string Urn, IReadOnlyList<string> AllowedValues);

/// <summary>Beschriftungen aus einem JSON-Schema: Feldnamen (<c>title</c>) und Verweise auf Codelisten.</summary>
internal sealed partial class PayloadSchema : IDisposable
{
    /// <summary>Schützt vor Schemas, die auf sich selbst verweisen.</summary>
    private const int MaxReferenceDepth = 20;

    private static readonly string[] Combinators = ["allOf", "anyOf", "oneOf", "then", "else"];

    private readonly JsonDocument _document;

    private PayloadSchema(JsonDocument document) => _document = document;

    public JsonElement Root => _document.RootElement;

    public string? Title => ReadString(Root, "title");

    public string? Id => ReadString(Root, "$id");

    /// <exception cref="JsonException">Kein gültiges JSON.</exception>
    public static PayloadSchema Parse(string json)
    {
        JsonDocument document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind == JsonValueKind.Object)
        {
            return new PayloadSchema(document);
        }

        document.Dispose();
        throw new JsonException("Das Schema ist kein JSON-Objekt.");
    }

    /// <summary>Alle Codelisten, auf die das Schema irgendwo verweist.</summary>
    public IReadOnlyList<CodeListReference> FindCodeLists()
    {
        List<CodeListReference> result = [];
        Collect(Root, result);
        return result;
    }

    /// <summary>Teilschemas, die für dieselbe Stelle gelten: Verweise und Kombinationen aufgelöst.</summary>
    public IReadOnlyList<JsonElement> Expand(JsonElement schema)
    {
        List<JsonElement> result = [];
        Expand(schema, result, 0);
        return result;
    }

    /// <summary>Wiederholbare Felder tragen den Namen oft nur beim einzelnen Eintrag (<c>items</c>).</summary>
    public string? FindTitle(IReadOnlyList<JsonElement> schemas) => ReadTitle(schemas) ?? ReadTitle(FindItems(schemas));

    public static CodeListReference? FindCodeList(IReadOnlyList<JsonElement> schemas) =>
        schemas.Select(ReadCodeList).FirstOrDefault(c => c is not null);

    public IReadOnlyList<JsonElement> FindProperty(IReadOnlyList<JsonElement> schemas, string name) =>
        FindFirst(schemas, "properties", name);

    public IReadOnlyList<JsonElement> FindItems(IReadOnlyList<JsonElement> schemas) => FindFirst(schemas, "items", null);

    public void Dispose() => _document.Dispose();

    private static string? ReadTitle(IReadOnlyList<JsonElement> schemas) =>
        schemas.Select(s => ReadString(s, "title")).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

    private IReadOnlyList<JsonElement> FindFirst(IReadOnlyList<JsonElement> schemas, string keyword, string? name)
    {
        foreach (JsonElement schema in schemas)
        {
            if (schema.TryGetProperty(keyword, out JsonElement found)
                && found.ValueKind == JsonValueKind.Object
                && (name is null || found.TryGetProperty(name, out found)))
            {
                return Expand(found);
            }
        }

        return [];
    }

    private void Expand(JsonElement schema, List<JsonElement> result, int depth)
    {
        if (schema.ValueKind != JsonValueKind.Object || depth > MaxReferenceDepth)
        {
            return;
        }

        result.Add(schema);
        if (ReadString(schema, "$ref") is { } reference && Resolve(reference) is { } target)
        {
            Expand(target, result, depth + 1);
        }

        foreach (string keyword in Combinators)
        {
            if (!schema.TryGetProperty(keyword, out JsonElement part))
            {
                continue;
            }

            foreach (JsonElement option in part.ValueKind == JsonValueKind.Array ? part.EnumerateArray().ToArray() : [part])
            {
                Expand(option, result, depth + 1);
            }
        }
    }

    /// <summary>Nur Verweise innerhalb des Dokuments (<c>#/…</c>); fremde Dateien werden nicht geladen.</summary>
    private JsonElement? Resolve(string reference)
    {
        if (reference == "#")
        {
            return Root;
        }

        if (!reference.StartsWith("#/", StringComparison.Ordinal))
        {
            return null;
        }

        JsonElement current = Root;
        foreach (string part in reference[2..].Split('/'))
        {
            string name = Uri.UnescapeDataString(part).Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal);
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(name, out current))
            {
                return null;
            }
        }

        return current;
    }

    private static void Collect(JsonElement element, List<CodeListReference> result)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                Collect(item, result);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            if (ReadCodeList(element) is { } reference)
            {
                result.Add(reference);
            }

            foreach (JsonProperty property in element.EnumerateObject())
            {
                Collect(property.Value, result);
            }
        }
    }

    private static CodeListReference? ReadCodeList(JsonElement schema)
    {
        // Nicht jede URN enthält „codeliste“ (z. B. …:schluessel:bundesland), die Beschreibung nennt sie dann aber so.
        if (ReadString(schema, "description") is not { } description
            || !description.Contains("codeliste", StringComparison.OrdinalIgnoreCase)
            || Urn().Match(description) is not { Success: true } match)
        {
            return null;
        }

        IReadOnlyList<string> allowed = schema.TryGetProperty("enum", out JsonElement values) && values.ValueKind == JsonValueKind.Array
            ? [.. values.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!)]
            : [];
        return new CodeListReference(match.Value, allowed);
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    [GeneratedRegex(@"\burn:[\w.:-]*\w", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Urn();
}
