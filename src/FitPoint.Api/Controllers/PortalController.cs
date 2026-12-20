using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.Portal;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

/// <summary>Zustellpunkte bei FIT-Connect verwalten. Die Zugangsdaten brauchen dafür Verwaltungsrecht.</summary>
[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/credentials/{credentialId:guid}/destinations")]
public sealed class PortalController(IPortalService portal) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PortalDestinationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<PortalDestinationDto>>> ListAsync(Guid credentialId, CancellationToken ct)
    {
        Result<IReadOnlyList<PortalDestinationDto>> result = await portal.ListAsync(credentialId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Legt einen Verwaltungs-Zustellpunkt bei FIT-Connect und in FitPoint an.</summary>
    [HttpPost]
    [ProducesResponseType<DeliveryPointDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DeliveryPointDetailsDto>> CreateAsync(
        Guid credentialId, CreatePortalDestinationRequest request, CancellationToken ct)
    {
        Result<DeliveryPointDetailsDto> result = await portal.CreateAsync(credentialId, request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    /// <summary>Ändert nur die angegebenen Felder.</summary>
    [HttpPatch("{destinationId:guid}")]
    [ProducesResponseType<PortalDestinationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PortalDestinationDto>> UpdateAsync(
        Guid credentialId, Guid destinationId, UpdatePortalDestinationRequest request, CancellationToken ct)
    {
        Result<PortalDestinationDto> result = await portal.UpdateAsync(credentialId, destinationId, request, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Lädt die öffentlichen Schlüssel eines Schlüsselsatzes hoch.</summary>
    [HttpPost("{destinationId:guid}/keys")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadKeysAsync(
        Guid credentialId, Guid destinationId, UploadKeysRequest request, CancellationToken ct) =>
        await portal.UploadKeysAsync(credentialId, destinationId, request.KeySetId, ct) is { } error ? Problem(error) : NoContent();
}
