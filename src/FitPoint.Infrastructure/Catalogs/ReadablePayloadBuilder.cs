using System.Text.Json;
using FitPoint.Application.Features.Catalogs;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>Durchläuft Fachdaten und Schema gemeinsam und ergänzt Feldnamen und Katalogwerte.</summary>
internal sealed class ReadablePayloadBuilder(PayloadSchema schema, CodeListLookup codeLists)
{
    private readonly SortedSet<string> _missing = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Codelisten, die beim Durchlaufen gebraucht wurden und fehlen.</summary>
    public IReadOnlyList<string> Missing => [.. _missing];

    public IReadOnlyList<ReadableNodeDto> Build(JsonElement payload)
    {
        IReadOnlyList<JsonElement> root = schema.Expand(schema.Root);
        return payload.ValueKind is JsonValueKind.Object or JsonValueKind.Array
            ? ReadChildren(payload, root)
            : [Read("1", null, payload, root)];
    }

    private ReadableNodeDto Read(string key, string? label, JsonElement value, IReadOnlyList<JsonElement> schemas)
    {
        if (value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            return new ReadableNodeDto(key, label, null, null, ReadChildren(value, schemas));
        }

        string? text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Null => string.Empty,
            _ => value.GetRawText(), // Zahlen genau so, wie sie übertragen werden
        };
        return new ReadableNodeDto(key, label, text, FindValueLabel(value, text, schemas), []);
    }

    private IReadOnlyList<ReadableNodeDto> ReadChildren(JsonElement value, IReadOnlyList<JsonElement> schemas)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            List<ReadableNodeDto> nodes = [];
            foreach (JsonProperty property in value.EnumerateObject())
            {
                IReadOnlyList<JsonElement> found = schema.FindProperty(schemas, property.Name);
                nodes.Add(Read(property.Name, schema.FindTitle(found), property.Value, found));
            }

            return nodes;
        }

        IReadOnlyList<JsonElement> items = schema.FindItems(schemas);
        return [.. value.EnumerateArray().Select((item, index) => Read($"{index + 1}", null, item, items))];
    }

    private string? FindValueLabel(JsonElement value, string? text, IReadOnlyList<JsonElement> schemas)
    {
        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return value.GetBoolean() ? "Ja" : "Nein";
        }

        if (value.ValueKind != JsonValueKind.String || PayloadSchema.FindCodeList(schemas) is not { } reference)
        {
            return null;
        }

        if (codeLists.Find(reference) is { } entries)
        {
            return entries.GetValueOrDefault(text!);
        }

        _missing.Add(reference.Urn);
        return null;
    }
}
