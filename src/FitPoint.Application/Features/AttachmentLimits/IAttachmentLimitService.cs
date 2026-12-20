using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.AttachmentLimits;

public interface IAttachmentLimitService
{
    /// <summary>Grenzen, die für eine Sendung an den Empfänger gelten.</summary>
    Task<Result<ApplicableLimitsDto>> GetApplicableAsync(Guid senderDeliveryPointId, Guid recipientDestinationId, CancellationToken ct);

    Task<Result<DestinationLimitsDto>> GetAsync(Guid deliveryPointId, CancellationToken ct);

    /// <summary>Beantragt bei FIT-Connect andere Grenzen; ein offener Antrag derselben Richtung wird ersetzt.</summary>
    Task<Result<DestinationLimitsDto>> RequestChangeAsync(Guid deliveryPointId, RequestLimitChangeRequest request, CancellationToken ct);

    Task<Result<DestinationLimitsDto>> WithdrawChangeAsync(Guid deliveryPointId, LimitSide side, CancellationToken ct);
}
