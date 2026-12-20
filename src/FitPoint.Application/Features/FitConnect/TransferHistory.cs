using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Verweist auf eine Einreichung oder Antwort bei FIT-Connect.</summary>
/// <param name="Id">Submission-ID bzw. Reply-ID.</param>
public sealed record TransmissionReference(
    Guid Id, Guid CaseId, MessageKind Kind, MessageDirection Direction, Guid? RecipientDestinationId);

public enum TransferEventType
{
    Created,
    Submitted,
    Notified,
    Forwarded,
    Accepted,
    Rejected,
    Deleted,
}

/// <summary>Ereignis aus dem Protokoll von FIT-Connect.</summary>
/// <param name="Issuer">Aussteller des Ereignisses, z. B. der Zustelldienst oder eine Destination-ID.</param>
/// <param name="Problems">Mitgegebene Befunde als Text.</param>
public sealed record TransferEventDto(TransferEventType Type, DateTimeOffset Time, string? Issuer, IReadOnlyList<string> Problems);
