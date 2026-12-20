using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Messages;

public interface IMessageExportService
{
    /// <summary>Packt Fachdaten, Metadaten, Kenndaten und Anhänge einer Nachricht in eine ZIP-Datei.</summary>
    Task<Result<MessageAttachmentContent>> ExportAsync(Guid messageId, CancellationToken ct);
}
