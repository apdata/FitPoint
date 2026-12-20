using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Portal;

/// <summary>Zustellpunkte bei FIT-Connect auflisten, anlegen und ändern, ohne das Self-Service-Portal zu öffnen.</summary>
public interface IPortalService
{
    Task<Result<IReadOnlyList<PortalDestinationDto>>> ListAsync(Guid credentialId, CancellationToken ct);

    /// <summary>Legt den Zustellpunkt bei FIT-Connect und in FitPoint an; die Schlüssel sind danach hinterlegt.</summary>
    Task<Result<DeliveryPointDetailsDto>> CreateAsync(
        Guid credentialId, CreatePortalDestinationRequest request, CancellationToken ct);

    Task<Result<PortalDestinationDto>> UpdateAsync(
        Guid credentialId, Guid destinationId, UpdatePortalDestinationRequest request, CancellationToken ct);

    /// <summary>Lädt beide öffentlichen Schlüssel hoch. Liefert null bei Erfolg.</summary>
    Task<Error?> UploadKeysAsync(Guid credentialId, Guid destinationId, Guid keySetId, CancellationToken ct);
}
