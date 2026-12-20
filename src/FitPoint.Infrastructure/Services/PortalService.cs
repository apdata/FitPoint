using FitPoint.Application.Common;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.KeySets;
using FitPoint.Application.Features.Portal;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class PortalService(
    FitPointDbContext db,
    FitConnectConnectionLoader connectionLoader,
    IDestinationAdministration administration,
    IKeySetService keySets,
    IValidator<CreatePortalDestinationRequest> createValidator,
    IValidator<UpdatePortalDestinationRequest> updateValidator,
    ILogger<PortalService> logger) : IPortalService
{
    public Task<Result<IReadOnlyList<PortalDestinationDto>>> ListAsync(Guid credentialId, CancellationToken ct) =>
        CallAsync<IReadOnlyList<PortalDestinationDto>>(
            credentialId,
            async connection =>
            {
                IReadOnlyList<ManagedDestination> destinations = await administration.ListAsync(connection, ct);
                Dictionary<Guid, Guid> known = await db.DeliveryPoints.ToDictionaryAsync(d => d.DestinationId, d => d.Id, ct);
                return
                [
                    .. destinations.Select(d => new PortalDestinationDto(
                        d.Destination,
                        d.NextStatuses,
                        known.TryGetValue(d.Destination.DestinationId, out Guid id) ? id : null)),
                ];
            },
            ct);

    public async Task<Result<DeliveryPointDetailsDto>> CreateAsync(
        Guid credentialId, CreatePortalDestinationRequest request, CancellationToken ct)
    {
        ValidationResult validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Der Zustellpunkt ist ungültig.");
        }

        if (await db.KeySets.AsNoTracking().FirstOrDefaultAsync(k => k.Id == request.KeySetId, ct) is not { } keySet)
        {
            return KeySetNotFound();
        }

        Result<ManagedDestination> created = await CallAsync(
            credentialId,
            connection => administration.CreateAsync(
                connection, new NewDestination(request, keySet.EncryptionPublicJwk, keySet.SignaturePublicJwk), ct),
            ct);
        if (!created.IsSuccess)
        {
            return created.Error!;
        }

        Guid destinationId = created.Value!.Destination.DestinationId;
        logger.LogInformation("Destination {DestinationId} bei FIT-Connect angelegt", destinationId);

        // Ab hier gibt es den Zustellpunkt schon; ein Abbruch darf die Schlüssel nicht mehr von ihm trennen.
        return await keySets.CreateDeliveryPointAsync(
            keySet.Id, new CreateDeliveryPointFromKeySetRequest(request.Name, destinationId, credentialId), CancellationToken.None);
    }

    public async Task<Result<PortalDestinationDto>> UpdateAsync(
        Guid credentialId, Guid destinationId, UpdatePortalDestinationRequest request, CancellationToken ct)
    {
        ValidationResult validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Angaben sind ungültig.");
        }

        Result<PortalDestinationDto> result = await CallAsync(
            credentialId,
            async connection =>
            {
                ManagedDestination updated = await administration.UpdateAsync(connection, destinationId, request, ct);
                Guid? deliveryPointId = await db.DeliveryPoints
                    .Where(d => d.DestinationId == destinationId)
                    .Select(d => (Guid?)d.Id)
                    .FirstOrDefaultAsync(ct);
                return new PortalDestinationDto(updated.Destination, updated.NextStatuses, deliveryPointId);
            },
            ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Destination {DestinationId} bei FIT-Connect geändert", destinationId);
        }

        return result;
    }

    public async Task<Error?> UploadKeysAsync(Guid credentialId, Guid destinationId, Guid keySetId, CancellationToken ct)
    {
        if (await db.KeySets.AsNoTracking().FirstOrDefaultAsync(k => k.Id == keySetId, ct) is not { } keySet)
        {
            return KeySetNotFound();
        }

        Result<bool> result = await CallAsync(
            credentialId,
            async connection =>
            {
                await administration.AddPublicKeyAsync(connection, destinationId, keySet.EncryptionPublicJwk, ct);
                await administration.AddPublicKeyAsync(connection, destinationId, keySet.SignaturePublicJwk, ct);
                return true;
            },
            ct);
        if (result.IsSuccess)
        {
            logger.LogInformation("Öffentliche Schlüssel zu Destination {DestinationId} hochgeladen", destinationId);
        }

        return result.Error;
    }

    private async Task<Result<T>> CallAsync<T>(Guid credentialId, Func<FitConnectConnection, Task<T>> call, CancellationToken ct)
    {
        try
        {
            return await connectionLoader.LoadForCredentialAsync(credentialId, ct) is { } connection
                ? Result<T>.Success(await call(connection))
                : Error.NotFound("credential-not-found", "Die Zugangsdaten wurden nicht gefunden.");
        }
        catch (FitConnectGatewayException ex)
        {
            return Error.Unprocessable("portal-unavailable", ex.Message);
        }
    }

    private static Error KeySetNotFound() => Error.NotFound("key-set-not-found", "Der Schlüsselsatz wurde nicht gefunden.");
}
