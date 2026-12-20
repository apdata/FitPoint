using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Messages;

public interface IMessageService
{
    /// <summary>Neueste Nachrichten zuerst.</summary>
    Task<IReadOnlyList<MessageListItemDto>> ListAsync(MessageQuery query, CancellationToken ct);

    Task<Result<MessageDetailsDto>> GetAsync(Guid id, CancellationToken ct);

    Task<Result<MessageDetailsDto>> UpdateFlagsAsync(Guid id, UpdateMessageFlagsRequest request, CancellationToken ct);

    /// <summary>Leistungs-URNs, die in Nachrichten vorkommen (für den Filter).</summary>
    Task<IReadOnlyList<string>> ListMessageTypesAsync(CancellationToken ct);

    Task<Result<MessageAttachmentContent>> GetAttachmentAsync(Guid messageId, Guid attachmentId, CancellationToken ct);

    /// <summary>
    /// Löscht eine Nachricht samt Anhängen nur lokal. Nicht erlaubt, solange sie bei FIT-Connect noch offen ist
    /// (eingehend unbestätigt, ausgehend in Versand).
    /// </summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);
}
