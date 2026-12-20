using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.AttachmentLimits;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

/// <summary>Grenzen für Anzahl und Größe von Anhängen bei FIT-Connect.</summary>
[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/delivery-points/{id:guid}/attachment-limits")]
public sealed class AttachmentLimitsController(IAttachmentLimitService limits) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<DestinationLimitsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DestinationLimitsDto>> GetAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await limits.GetAsync(id, ct));

    /// <summary>Grenzen für eine Sendung dieses Zustellpunkts an einen Empfänger.</summary>
    [HttpGet("to/{recipientDestinationId:guid}")]
    [ProducesResponseType<ApplicableLimitsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ApplicableLimitsDto>> GetApplicableAsync(Guid id, Guid recipientDestinationId, CancellationToken ct) =>
        ToActionResult(await limits.GetApplicableAsync(id, recipientDestinationId, ct));

    /// <summary>Beantragt andere Grenzen; ein offener Antrag derselben Richtung wird ersetzt.</summary>
    [HttpPost("change-request")]
    [ProducesResponseType<DestinationLimitsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DestinationLimitsDto>> RequestChangeAsync(
        Guid id, RequestLimitChangeRequest request, CancellationToken ct) =>
        ToActionResult(await limits.RequestChangeAsync(id, request, ct));

    /// <summary>Zieht einen offenen Antrag zurück.</summary>
    [HttpDelete("change-request/{side}")]
    [ProducesResponseType<DestinationLimitsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DestinationLimitsDto>> WithdrawChangeAsync(Guid id, LimitSide side, CancellationToken ct) =>
        ToActionResult(await limits.WithdrawChangeAsync(id, side, ct));

    private ActionResult<T> ToActionResult<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
