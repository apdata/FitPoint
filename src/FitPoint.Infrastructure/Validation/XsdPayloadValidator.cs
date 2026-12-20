using System.Xml;
using System.Xml.Schema;
using FitPoint.Application.Features.Validation;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.Validation;

/// <summary>
/// XSD-Prüfung mit System.Xml. Aus Sicherheitsgründen werden weder DTDs noch externe Ressourcen geladen;
/// Schemas mit <c>xs:import</c>/<c>xs:include</c> anderer Dateien lassen sich daher nicht vollständig prüfen.
/// </summary>
internal sealed class XsdPayloadValidator : IPayloadSchemaValidator
{
    private const int MaxIssues = 200;

    public PayloadFormat Format => PayloadFormat.Xml;

    public IReadOnlyList<ValidationIssueDto> Validate(string schema, string content)
    {
        XmlSchemaSet schemas = LoadSchema(schema);
        List<ValidationIssueDto> issues = [];
        XmlReaderSettings settings = new()
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            ValidationFlags = XmlSchemaValidationFlags.ReportValidationWarnings,
        };
        settings.ValidationEventHandler += (_, e) =>
        {
            if (issues.Count < MaxIssues)
            {
                issues.Add(new ValidationIssueDto(
                    $"Zeile {e.Exception.LineNumber}, Spalte {e.Exception.LinePosition}", e.Message));
            }
        };

        using StringReader text = new(content);
        using XmlReader reader = XmlReader.Create(text, settings);
        while (reader.Read())
        {
        }

        return issues;
    }

    public void CheckSchema(string schema) => LoadSchema(schema);

    private static XmlSchemaSet LoadSchema(string schema)
    {
        try
        {
            XmlSchemaSet set = new() { XmlResolver = null };
            using StringReader text = new(schema);
            using XmlReader reader = XmlReader.Create(text, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            set.Add(null, reader);
            set.Compile();
            return set;
        }
        catch (Exception ex) when (ex is XmlException or XmlSchemaException)
        {
            throw new InvalidSchemaException("Das XSD ist nicht verwendbar: " + ex.Message, ex);
        }
    }
}
