namespace FitPoint.Application.Common;

/// <summary>MIME-Typ aus der Dateiendung für übliche Anhänge; sonst <c>application/octet-stream</c>.</summary>
public static class MimeTypes
{
    public const string Fallback = "application/octet-stream";

    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".xml"] = "application/xml",
        [".json"] = "application/json",
        [".txt"] = "text/plain",
        [".csv"] = "text/csv",
        [".htm"] = "text/html",
        [".html"] = "text/html",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".tif"] = "image/tiff",
        [".tiff"] = "image/tiff",
        [".svg"] = "image/svg+xml",
        [".zip"] = "application/zip",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".odt"] = "application/vnd.oasis.opendocument.text",
        [".ods"] = "application/vnd.oasis.opendocument.spreadsheet",
        [".p7s"] = "application/pkcs7-signature",
    };

    /// <summary>Angegebenen Typ übernehmen, sonst aus der Endung ableiten.</summary>
    public static string Resolve(string? mimeType, string fileName) =>
        !string.IsNullOrWhiteSpace(mimeType) ? mimeType.Trim()
            : ByExtension.TryGetValue(Path.GetExtension(fileName), out string? byExtension) ? byExtension
            : Fallback;
}
