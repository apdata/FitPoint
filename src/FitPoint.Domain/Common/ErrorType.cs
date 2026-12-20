namespace FitPoint.Domain.Common;

/// <summary>Kategorie eines erwarteten Fehlers. Die API bildet sie auf HTTP-Statuscodes ab.</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unprocessable,
}
