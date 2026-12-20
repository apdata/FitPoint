using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

internal sealed class MessageExportService(FitPointDbContext db) : IMessageExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Umlaute lesbar; die Datei landet nicht in HTML
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<Result<MessageAttachmentContent>> ExportAsync(Guid messageId, CancellationToken ct)
    {
        Message? message = await db.Messages.AsNoTracking()
            .Include(m => m.DeliveryPoint)
            .Include(m => m.Attachments)
            .FirstOrDefaultAsync(m => m.Id == messageId, ct);
        if (message is null)
        {
            return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
        }

        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            List<(MessageAttachment Attachment, string Path)> attachments = NameAttachments(message.Attachments);
            AddText(archive, "nachricht.json", Describe(message, attachments));
            AddText(archive, message.Format == PayloadFormat.Xml ? "fachdaten.xml" : "fachdaten.json", message.OriginalPayload);
            AddText(archive, "metadaten.json", message.MetadataJson);
            AddText(archive, "empfangspruefung.txt", message.ReceiveReport);
            foreach ((MessageAttachment attachment, string path) in attachments)
            {
                Add(archive, path, attachment.Content);
            }
        }

        return new MessageAttachmentContent($"{message.SubmissionId ?? message.Id}.zip", "application/zip", stream.ToArray());
    }

    private static string Describe(Message message, List<(MessageAttachment Attachment, string Path)> attachments) =>
        JsonSerializer.Serialize(
            new
            {
                message.Direction,
                message.Kind,
                message.Status,
                message.Subject,
                DeliveryPoint = message.DeliveryPoint!.Name,
                DeliveryPointDestinationId = message.DeliveryPoint.DestinationId,
                message.RecipientDestinationId,
                message.SubmissionId,
                message.CaseId,
                Service = message.MessageType,
                message.ServiceName,
                message.Region,
                message.Format,
                message.DataSchemaUri,
                message.CreatedAt,
                message.TransferredAt,
                message.LastError,
                Attachments = attachments.Select(a => new
                {
                    File = a.Path,
                    OriginalFileName = a.Attachment.FileName,
                    a.Attachment.AttachmentId,
                    a.Attachment.MimeType,
                    a.Attachment.Description,
                    a.Attachment.Purpose,
                    a.Attachment.Size,
                }),
            },
            JsonOptions);

    /// <summary>
    /// Vergibt sichere, eindeutige Namen. Dateinamen stammen vom Absender; Pfadanteile dürfen beim Entpacken nicht aus dem
    /// Zielordner herausführen.
    /// </summary>
    private static List<(MessageAttachment Attachment, string Path)> NameAttachments(IEnumerable<MessageAttachment> attachments)
    {
        HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);
        List<(MessageAttachment, string)> result = [];
        foreach (MessageAttachment attachment in attachments.OrderBy(a => a.FileName, StringComparer.Ordinal))
        {
            string name = SafeFileName(attachment);
            string candidate = name;
            for (int i = 2; !used.Add(candidate); i++)
            {
                candidate = $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}";
            }

            result.Add((attachment, "anhaenge/" + candidate));
        }

        return result;
    }

    private static string SafeFileName(MessageAttachment attachment)
    {
        string name = (attachment.FileName ?? "").Split('/', '\\')[^1];
        name = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim().TrimEnd('.');
        return name.Length == 0 ? $"{attachment.AttachmentId}.bin" : name;
    }

    private static void AddText(ZipArchive archive, string path, string? text)
    {
        if (text is not null)
        {
            Add(archive, path, Encoding.UTF8.GetBytes(text));
        }
    }

    private static void Add(ZipArchive archive, string path, byte[] content)
    {
        using Stream entry = archive.CreateEntry(path).Open();
        entry.Write(content);
    }
}
