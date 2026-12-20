using System.Linq.Expressions;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Liest und verwaltet gespeicherte Nachrichten, ein- und ausgehend. Arbeitet nur auf der lokalen Datenbank; Abruf,
/// Annahme und Versand liegen in eigenen Diensten.
/// </summary>
internal sealed class MessageService(FitPointDbContext db) : IMessageService
{
    public async Task<IReadOnlyList<MessageListItemDto>> ListAsync(MessageQuery filter, CancellationToken ct)
    {
        IQueryable<Message> query = db.Messages.AsNoTracking();
        if (filter.Direction is { } direction)
        {
            query = query.Where(m => m.Direction == direction);
        }

        if (filter.DeliveryPointId is { } deliveryPointId)
        {
            query = query.Where(m => m.DeliveryPointId == deliveryPointId);
        }

        if (filter.UnreadOnly)
        {
            query = query.Where(m => !m.IsRead);
        }

        if (filter.Archived is { } archived)
        {
            query = query.Where(m => m.IsArchived == archived);
        }

        if (filter.Status is { } status)
        {
            query = query.Where(m => m.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(filter.MessageType))
        {
            query = query.Where(m => m.MessageType == filter.MessageType);
        }

        if (filter.ErrorsOnly)
        {
            query = query.Where(m => m.Status == MessageStatus.Failed
                || m.Status == MessageStatus.Rejected
                || m.LastError != null
                || m.IsAcceptable == false);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            string term = filter.Search.Trim();
            if (Guid.TryParse(term, out Guid id))
            {
                query = query.Where(m => m.SubmissionId == id || m.CaseId == id || m.Id == id);
            }
            else
            {
                term = term.ToLower();
                query = query.Where(m =>
                    (m.Subject != null && m.Subject.ToLower().Contains(term))
                    || (m.MessageType != null && m.MessageType.ToLower().Contains(term))
                    || m.DeliveryPoint!.Name.ToLower().Contains(term));
            }
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .Take(Math.Clamp(filter.Limit, 1, 500))
            .Select(Projection)
            .ToListAsync(ct);
    }

    public async Task<Result<MessageDetailsDto>> GetAsync(Guid id, CancellationToken ct)
    {
        MessageDetailsDto? details = await db.Messages.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(DetailsProjection)
            .FirstOrDefaultAsync(ct);
        return details is null ? NotFound() : details;
    }

    public async Task<Result<MessageDetailsDto>> UpdateFlagsAsync(Guid id, UpdateMessageFlagsRequest request, CancellationToken ct)
    {
        Message? message = await db.Messages.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (message is null)
        {
            return NotFound();
        }

        message.IsRead = request.IsRead ?? message.IsRead;
        message.IsArchived = request.IsArchived ?? message.IsArchived;
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<IReadOnlyList<string>> ListMessageTypesAsync(CancellationToken ct) =>
        await db.Messages.AsNoTracking()
            .Where(m => m.MessageType != null)
            .Select(m => m.MessageType!)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync(ct);

    public async Task<Result<MessageAttachmentContent>> GetAttachmentAsync(Guid messageId, Guid attachmentId, CancellationToken ct)
    {
        MessageAttachmentContent? content = await db.MessageAttachments.AsNoTracking()
            .Where(a => a.MessageId == messageId && a.Id == attachmentId)
            .Select(a => new MessageAttachmentContent(a.FileName ?? (a.AttachmentId + ".bin"), a.MimeType, a.Content))
            .FirstOrDefaultAsync(ct);
        return content is null
            ? Error.NotFound("attachment-not-found", "Der Anhang wurde nicht gefunden.")
            : content;
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        Message? message = await db.Messages.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (message is null)
        {
            return NotFound();
        }

        // Offene Vorgänge behalten: Annahme, Ablehnung und Versand brauchen den Datensatz noch.
        string? blocked = message.Status switch
        {
            MessageStatus.AwaitingAcknowledgement =>
                "Die Einreichung ist bei FIT-Connect noch nicht bestätigt. Bitte erst annehmen oder ablehnen.",
            MessageStatus.Pending or MessageStatus.Sending => "Die Nachricht wird gerade versendet.",
            _ => null,
        };
        if (blocked is not null)
        {
            return Error.Conflict("message-open", blocked);
        }

        db.Messages.Remove(message); // Anhänge per Kaskade
        await db.SaveChangesAsync(ct);
        return null;
    }

    private static Error NotFound() => Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");

    // Als Ausdruck, damit EF nur diese Spalten lädt und nicht die Fachdaten jeder Nachricht.
    internal static readonly Expression<Func<Message, MessageListItemDto>> Projection = m => new MessageListItemDto(
        m.Id,
        m.Direction,
        m.Kind,
        m.DeliveryPointId,
        m.DeliveryPoint!.Name,
        m.RecipientDestinationId,
        m.SubmissionId,
        m.CaseId,
        m.Subject,
        m.MessageType,
        m.Format,
        m.Status,
        m.IsRead,
        m.IsArchived,
        m.LastError,
        m.CreatedAt,
        m.TransferredAt,
        m.IsAcceptable,
        m.Attachments.Count);

    private static readonly Expression<Func<Message, MessageDetailsDto>> DetailsProjection = m => new MessageDetailsDto(
        m.Id,
        m.Direction,
        m.Kind,
        m.DeliveryPointId,
        m.DeliveryPoint!.Name,
        m.DeliveryPoint!.DestinationId,
        m.RecipientDestinationId,
        m.SubmissionId,
        m.CaseId,
        m.Subject,
        m.MessageType,
        m.Format,
        m.Status,
        m.IsRead,
        m.IsArchived,
        m.LastError,
        m.CreatedAt,
        m.TransferredAt,
        m.OriginalPayload,
        m.DataSchemaUri,
        m.MetadataJson,
        m.ReceiveReport,
        m.IsAcceptable,
        m.Attachments
            .OrderBy(a => a.FileName)
            .Select(a => new MessageAttachmentDto(a.Id, a.AttachmentId, a.FileName, a.MimeType, a.Description, a.Purpose, a.Size))
            .ToList(),
        m.ReplyToMessageId,
        m.Direction == MessageDirection.Incoming && m.ReplyEncryptionKey != null,
        ReplySchemas.Parse(m.ReplySchemasJson),
        m.ProtectedReplyKey != null,
        m.ServiceName,
        m.Region,
        ExternalReplyChannels.Parse(m.ExternalReplyChannelJson));
}
