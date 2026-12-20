using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Validation;

/// <param name="MessageTypeId">Schema des Nachrichtentyps verwenden (vorrangig).</param>
/// <param name="SchemaUri">Sonst: Schema von dieser URI laden.</param>
public sealed record ValidatePayloadRequest(PayloadFormat Format, string Content, Guid? MessageTypeId, string? SchemaUri);

/// <param name="Path">JSON-Pointer bzw. Zeile/Spalte im XML; leer bei Fehlern des ganzen Dokuments.</param>
public sealed record ValidationIssueDto(string Path, string Message);

/// <param name="WellFormed">Syntax in Ordnung (gültiges JSON bzw. wohlgeformtes XML).</param>
/// <param name="SchemaChecked">Gegen ein Schema geprüft; false, wenn keines verfügbar war.</param>
/// <param name="SchemaSource">Woher das Schema kam, z. B. Name des Nachrichtentyps oder die URI.</param>
public sealed record PayloadValidationResultDto(
    bool WellFormed,
    bool SchemaChecked,
    bool IsValid,
    string? SchemaSource,
    string? Hint,
    IReadOnlyList<ValidationIssueDto> Issues);
