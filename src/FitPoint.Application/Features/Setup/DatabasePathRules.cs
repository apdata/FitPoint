using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Setup;

/// <summary>Prüft einen vom Benutzer übergebenen Datenbankpfad.</summary>
public static class DatabasePathRules
{
    public static Error? Validate(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return InvalidPath("Bitte einen Speicherort für die Datenbank angeben.");
        }

        if (!Path.IsPathFullyQualified(path))
        {
            return InvalidPath("Der Pfad muss vollständig sein, z. B. C:\\Daten\\fitpoint.db.");
        }

        if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return InvalidPath("Der Pfad enthält ungültige Zeichen.");
        }

        return null;
    }

    private static Error InvalidPath(string message) =>
        Error.Validation(message, new Dictionary<string, string[]> { ["path"] = [message] });
}
