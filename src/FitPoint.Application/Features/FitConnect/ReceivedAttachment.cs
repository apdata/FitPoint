namespace FitPoint.Application.Features.FitConnect;

/// <summary>Entschlüsselter Anhang einer abgerufenen Einreichung.</summary>
public sealed record ReceivedAttachment(
    Guid AttachmentId, string? FileName, string MimeType, string? Description, string Purpose, byte[] Content);
