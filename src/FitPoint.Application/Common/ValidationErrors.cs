using FitPoint.Domain.Common;
using FluentValidation.Results;

namespace FitPoint.Application.Common;

public static class ValidationErrors
{
    /// <summary>Wandelt ein FluentValidation-Ergebnis in einen Validierungsfehler mit camelCase-Feldnamen.</summary>
    public static Error ToError(this ValidationResult validation, string message) =>
        Error.Validation(
            message,
            validation.Errors
                .GroupBy(e => char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName[1..])
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()));

    public static Error Field(string field, string message) =>
        Error.Validation(message, new Dictionary<string, string[]> { [field] = [message] });
}
