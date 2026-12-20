using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Common;

/// <summary>Syntaxprüfung von Fachdaten (JSON bzw. XML), ohne Schema.</summary>
public static class PayloadSyntax
{
    /// <summary>Liefert null, wenn der Inhalt wohlgeformt ist, sonst die Fehlermeldung des Parsers.</summary>
    public static string? FindSyntaxError(PayloadFormat format, string content)
    {
        try
        {
            if (format == PayloadFormat.Xml)
            {
                _ = XDocument.Parse(content);
            }
            else
            {
                using JsonDocument _ = JsonDocument.Parse(content);
            }

            return null;
        }
        catch (Exception ex) when (ex is JsonException or XmlException)
        {
            return ex.Message;
        }
    }

    public static bool IsWellFormed(PayloadFormat format, string content) => FindSyntaxError(format, content) is null;
}
