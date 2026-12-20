using FitPoint.Application.Features.Validation;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.Validation;

/// <summary>Prüft Fachdaten eines Formats gegen ein Schema. Weitere Formate werden als zusätzliche Implementierung registriert.</summary>
internal interface IPayloadSchemaValidator
{
    PayloadFormat Format { get; }

    /// <summary>Liefert die gefundenen Abweichungen; leer heißt gültig.</summary>
    /// <exception cref="InvalidSchemaException">Das Schema selbst ist nicht verwendbar.</exception>
    IReadOnlyList<ValidationIssueDto> Validate(string schema, string content);

    /// <exception cref="InvalidSchemaException">Das Schema ist nicht verwendbar.</exception>
    void CheckSchema(string schema);
}

internal sealed class InvalidSchemaException(string message, Exception? inner = null) : Exception(message, inner);
