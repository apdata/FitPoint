using FitPoint.Application.Common;
using FitPoint.Application.Features.Validation;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.Catalogs;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Prüft zuerst die Syntax, dann gegen das Schema: das des Nachrichtentyps (dort zwischengespeichert) oder das unter
/// der angegebenen URI. Ein fehlendes oder nicht ladbares Schema ist kein Fehler, sondern ein Hinweis im Ergebnis.
/// </summary>
internal sealed class PayloadValidationService(
    FitPointDbContext db,
    SchemaStore schemas,
    IEnumerable<IPayloadSchemaValidator> validators,
    TimeProvider clock,
    ILogger<PayloadValidationService> logger) : IPayloadValidationService
{
    public async Task<Result<PayloadValidationResultDto>> ValidateAsync(ValidatePayloadRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Format))
        {
            return ValidationErrors.Field("format", "Unbekanntes Format.");
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return ValidationErrors.Field("content", "Bitte einen Inhalt angeben.");
        }

        if (PayloadSyntax.FindSyntaxError(request.Format, request.Content) is { } syntaxError)
        {
            return new PayloadValidationResultDto(false, false, false, null, null, [new ValidationIssueDto(string.Empty, syntaxError)]);
        }

        MessageType? type = null;
        if (request.MessageTypeId is { } typeId)
        {
            type = await db.MessageTypes.FirstOrDefaultAsync(t => t.Id == typeId, ct);
            if (type is null)
            {
                return Error.NotFound("message-type-not-found", "Der Nachrichtentyp wurde nicht gefunden.");
            }
        }

        string? schemaUri = type?.SchemaUri ?? request.SchemaUri;
        string source = type is null ? schemaUri ?? string.Empty : $"Nachrichtentyp „{type.Name}“";
        string? schema = type?.SchemaContent;
        if (schema is null)
        {
            if (string.IsNullOrWhiteSpace(schemaUri))
            {
                return Unchecked("Kein Schema angegeben: Nur die Syntax wurde geprüft.");
            }

            try
            {
                schema = (await schemas.GetAsync(schemaUri, request.Format, ct)).Content;
            }
            catch (SchemaDownloadException ex)
            {
                logger.LogWarning(ex, "Schema {SchemaUri} nicht ladbar", schemaUri);
                return Unchecked($"Schema nicht geladen ({ex.Message}). Nur die Syntax wurde geprüft. Das Schema lässt sich unter „Schemas und Kataloge“ hinterlegen.");
            }

            if (type is not null)
            {
                // Für spätere Prüfungen ohne Netz beim Typ merken.
                type.SchemaContent = schema;
                type.SchemaLoadedAt = clock.GetUtcNow();
                await db.SaveChangesAsync(ct);
            }
        }

        IPayloadSchemaValidator? validator = validators.FirstOrDefault(v => v.Format == request.Format);
        if (validator is null)
        {
            return Unchecked($"Für das Format {request.Format} gibt es keine Schemaprüfung.");
        }

        try
        {
            IReadOnlyList<ValidationIssueDto> issues = validator.Validate(schema, request.Content);
            return new PayloadValidationResultDto(true, true, issues.Count == 0, source, null, issues);
        }
        catch (InvalidSchemaException ex)
        {
            return Unchecked(ex.Message + " Nur die Syntax wurde geprüft.");
        }
    }

    private static PayloadValidationResultDto Unchecked(string hint) => new(true, false, true, null, hint, []);
}
