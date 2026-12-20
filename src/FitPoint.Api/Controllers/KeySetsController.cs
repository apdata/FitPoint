using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.KeySets;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

/// <summary>Schlüssel-Assistent: Schlüssel erzeugen, öffentliche Teile ausgeben, Zustellpunkt anlegen.</summary>
[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/key-sets")]
public sealed class KeySetsController(IKeySetService keySets) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<KeySetDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<KeySetDto>>> ListAsync(CancellationToken ct) => Ok(await keySets.ListAsync(ct));

    [HttpPost]
    [ProducesResponseType<KeySetDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<KeySetDto>> CreateAsync(CreateKeySetRequest request, CancellationToken ct)
    {
        Result<KeySetDto> result = await keySets.CreateAsync(request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await keySets.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();

    /// <summary>Legt den Verwaltungs-Zustellpunkt an; die Schlüssel gehen an ihn über.</summary>
    [HttpPost("{id:guid}/delivery-point")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> CreateDeliveryPointAsync(
        Guid id, CreateDeliveryPointFromKeySetRequest request, CancellationToken ct)
    {
        Result<DeliveryPointDetailsDto> result = await keySets.CreateDeliveryPointAsync(id, request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    /// <summary>Schlüsselwechsel: Ein bestehender Verwaltungs-Zustellpunkt übernimmt die Schlüssel.</summary>
    [HttpPut("{id:guid}/delivery-point/{deliveryPointId:guid}")]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> AssignAsync(Guid id, Guid deliveryPointId, CancellationToken ct)
    {
        Result<DeliveryPointDetailsDto> result = await keySets.AssignAsync(id, deliveryPointId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }
}
