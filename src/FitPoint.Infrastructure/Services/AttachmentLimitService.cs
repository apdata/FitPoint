using FitPoint.Application.Common;
using FitPoint.Application.Features.AttachmentLimits;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Common;
using FitPoint.Infrastructure.FitConnect;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class AttachmentLimitService(
    FitConnectConnectionLoader connectionLoader,
    IAttachmentLimitGateway gateway,
    IValidator<RequestLimitChangeRequest> validator,
    ILogger<AttachmentLimitService> logger) : IAttachmentLimitService
{
    public Task<Result<ApplicableLimitsDto>> GetApplicableAsync(
        Guid senderDeliveryPointId, Guid recipientDestinationId, CancellationToken ct) =>
        CallAsync(
            senderDeliveryPointId,
            async sender =>
            {
                // Das SDK bietet die gemeinsame Grenze zweier Zustellpunkte nicht öffentlich an; deshalb hier berechnet.
                DestinationLimitsDto own = await gateway.GetAsync(sender, sender.DestinationId, ct);
                DestinationLimitsDto? recipient = await TryGetAsync(sender, recipientDestinationId, ct);
                AttachmentLimitDto? limit = Smallest(own.Platform, own.Send.Current, recipient?.Receive.Current);
                return new ApplicableLimitsDto(
                    limit ?? throw new FitConnectGatewayException("FIT-Connect nennt keine Grenzen für Anhänge."),
                    recipient?.Receive.Current is not null);
            },
            ct);

    public Task<Result<DestinationLimitsDto>> GetAsync(Guid deliveryPointId, CancellationToken ct) =>
        CallAsync(deliveryPointId, connection => gateway.GetAsync(connection, connection.DestinationId, ct), ct);

    public async Task<Result<DestinationLimitsDto>> RequestChangeAsync(
        Guid deliveryPointId, RequestLimitChangeRequest request, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Der Antrag ist ungültig.");
        }

        Result<DestinationLimitsDto> result = await CallAsync(
            deliveryPointId, connection => gateway.RequestChangeAsync(connection, request, ct), ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Andere Anhangsgrenzen ({Side}) für Zustellpunkt {DeliveryPointId} beantragt", request.Side, deliveryPointId);
        }

        return result;
    }

    public Task<Result<DestinationLimitsDto>> WithdrawChangeAsync(Guid deliveryPointId, LimitSide side, CancellationToken ct) =>
        CallAsync(deliveryPointId, connection => gateway.WithdrawChangeAsync(connection, side, ct), ct);

    /// <summary>Fremde Zustellpunkte geben ihre Grenzen womöglich nicht preis.</summary>
    private async Task<DestinationLimitsDto?> TryGetAsync(FitConnectConnection sender, Guid destinationId, CancellationToken ct)
    {
        try
        {
            return await gateway.GetAsync(sender, destinationId, ct);
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogInformation("Anhangsgrenzen von Destination {DestinationId} nicht abrufbar: {Reason}", destinationId, ex.Message);
            return null;
        }
    }

    private static AttachmentLimitDto? Smallest(params AttachmentLimitDto?[] limits)
    {
        List<AttachmentLimitDto> known = [.. limits.OfType<AttachmentLimitDto>()];
        return known.Count == 0
            ? null
            : new AttachmentLimitDto(known.Min(l => l.MaxCount), known.Min(l => l.MaxFileBytes), known.Min(l => l.MaxTotalBytes));
    }

    private async Task<Result<T>> CallAsync<T>(Guid deliveryPointId, Func<FitConnectConnection, Task<T>> call, CancellationToken ct)
    {
        try
        {
            return await connectionLoader.LoadAsync(deliveryPointId, ct) is { } connection
                ? Result<T>.Success(await call(connection))
                : Error.NotFound("delivery-point-not-found", "Der Zustellpunkt wurde nicht gefunden.");
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogInformation("Anhangsgrenzen über Zustellpunkt {DeliveryPointId} nicht abrufbar: {Reason}", deliveryPointId, ex.Message);
            return Error.Unprocessable(
                "limits-unavailable",
                $"Die Anhangsgrenzen sind nicht abrufbar. Nötig sind Zugangsdaten mit Verwaltungsrecht. Meldung: {ex.Message}");
        }
    }
}
