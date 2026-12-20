using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Sync;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/delivery-points")]
public sealed class DeliveryPointsController(IDeliveryPointService deliveryPoints, ISyncService sync) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DeliveryPointListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DeliveryPointListItemDto>>> ListAsync(
        [FromQuery] string? search, [FromQuery] bool includeInactive, CancellationToken ct) =>
        Ok(await deliveryPoints.ListAsync(search, includeInactive, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> GetAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await deliveryPoints.GetAsync(id, ct));

    [HttpPost]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> CreateAsync(SaveDeliveryPointRequest request, CancellationToken ct)
    {
        Result<DeliveryPointDetailsDto> result = await deliveryPoints.CreateAsync(request, ct);
        return result.IsSuccess ? Created($"{Request.Path}/{result.Value!.Id}", result.Value) : Problem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> UpdateAsync(Guid id, SaveDeliveryPointRequest request, CancellationToken ct) =>
        ToActionResult(await deliveryPoints.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await deliveryPoints.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();

    [HttpPost("{id:guid}/keys")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> AddKeyAsync(Guid id, AddKeyRequest request, CancellationToken ct) =>
        ToActionResult(await deliveryPoints.AddKeyAsync(id, request, ct));

    [HttpDelete("{id:guid}/keys/{keyId:guid}")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> RemoveKeyAsync(Guid id, Guid keyId, CancellationToken ct) =>
        ToActionResult(await deliveryPoints.RemoveKeyAsync(id, keyId, ct));

    /// <summary>Meldet sich bei FIT-Connect an und liest die Konfiguration des Zustellpunkts. Fehler stehen im Ergebnis.</summary>
    [HttpPost("{id:guid}/connection-test")]
    [ProducesResponseType<ConnectionTestResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConnectionTestResultDto>> TestConnectionAsync(Guid id, CancellationToken ct)
    {
        Result<ConnectionTestResultDto> result = await deliveryPoints.TestConnectionAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Ruft neue Einreichungen dieses Zustellpunkts ab. Fehler stehen im Ergebnis.</summary>
    [HttpPost("{id:guid}/sync")]
    [ProducesResponseType<DeliveryPointSyncResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DeliveryPointSyncResultDto>> SyncAsync(Guid id, CancellationToken ct)
    {
        Result<DeliveryPointSyncResultDto> result = await sync.SyncAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    private ActionResult<DeliveryPointDetailsDto> ToActionResult(Result<DeliveryPointDetailsDto> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
