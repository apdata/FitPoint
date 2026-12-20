namespace FitPoint.Domain.Common;

/// <summary>Erwarteter Fehler mit maschinenlesbarem Code, Meldung und optionalen Feldfehlern.</summary>
public sealed record Error(
    ErrorType Type,
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error Validation(string message, IReadOnlyDictionary<string, string[]> fieldErrors) =>
        new(ErrorType.Validation, "validation-failed", message, fieldErrors);

    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);

    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);

    public static Error Unprocessable(string code, string message) => new(ErrorType.Unprocessable, code, message);
}
