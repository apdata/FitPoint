using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FitPoint.Application.Features.Validation;
using FitPoint.Domain.Enums;
using Json.Schema;

namespace FitPoint.Infrastructure.Validation;

/// <summary>JSON-Schema-Prüfung mit JsonSchema.Net, derselben Bibliothek wie im FIT-Connect-SDK.</summary>
internal sealed class JsonSchemaPayloadValidator : IPayloadSchemaValidator
{
    private const int MaxIssues = 200;

    /// <summary>Sammel-Schlüsselwörter, deren Meldung nur auf Fehler in Unterelementen verweist.</summary>
    private static readonly HashSet<string> SummaryKeywords = ["properties", "items", "prefixItems", "allOf", "$ref"];

    private readonly ConcurrentDictionary<string, JsonSchema> _schemas = new(StringComparer.Ordinal);

    public PayloadFormat Format => PayloadFormat.Json;

    public IReadOnlyList<ValidationIssueDto> Validate(string schema, string content)
    {
        JsonSchema parsed = _schemas.GetOrAdd(Hash(schema), _ => Parse(schema));
        using JsonDocument document = JsonDocument.Parse(content);
        EvaluationResults results = parsed.Evaluate(
            document.RootElement,
            new EvaluationOptions { OutputFormat = OutputFormat.List, RequireFormatValidation = true });
        if (results.IsValid)
        {
            return [];
        }

        IEnumerable<EvaluationResults> nodes = results.Details is { Count: > 0 } details ? details : [results];
        return
        [
            .. nodes
                .Where(d => d.Errors is { Count: > 0 })
                .SelectMany(d => d.Errors!
                    .Where(e => !SummaryKeywords.Contains(e.Key))
                    .Select(e => new ValidationIssueDto(d.InstanceLocation.ToString(), e.Value)))
                .Distinct()
                .Take(MaxIssues),
        ];
    }

    public void CheckSchema(string schema) => Parse(schema);

    private static JsonSchema Parse(string schema)
    {
        try
        {
            // Eigene Registrierung je Schema: Die globale lässt dieselbe $id nur einmal zu.
            return JsonSchema.FromText(schema, new BuildOptions { SchemaRegistry = new SchemaRegistry() });
        }
        catch (Exception ex) when (ex is JsonException or JsonSchemaException or ArgumentException or InvalidOperationException)
        {
            throw new InvalidSchemaException("Das JSON-Schema ist nicht lesbar: " + ex.Message, ex);
        }
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
