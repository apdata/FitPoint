using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Queue;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/delivery-points/{deliveryPointId:guid}/queue")]
public sealed class SubmissionQueueController(ISubmissionQueueService queue) : ApiControllerBase
{
    /// <summary>Einreichungen, die bei FIT-Connect für den Zustellpunkt bereitliegen.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<QueuedSubmissionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<QueuedSubmissionDto>>> ListAsync(Guid deliveryPointId, CancellationToken ct)
    {
        Result<IReadOnlyList<QueuedSubmissionDto>> result = await queue.ListAsync(deliveryPointId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Ereignisse einer wartenden Einreichung bei FIT-Connect, älteste zuerst, ohne sie abzurufen.</summary>
    [HttpGet("{submissionId:guid}/history")]
    [ProducesResponseType<IReadOnlyList<TransferEventDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<TransferEventDto>>> GetHistoryAsync(
        Guid deliveryPointId, Guid submissionId, [FromQuery, BindRequired] Guid caseId, CancellationToken ct)
    {
        Result<IReadOnlyList<TransferEventDto>> result = await queue.GetHistoryAsync(deliveryPointId, submissionId, caseId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Lehnt eine Einreichung endgültig ab, ohne sie abzurufen. Verlangt <c>confirmed: true</c>.</summary>
    [HttpPost("{submissionId:guid}/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RejectAsync(
        Guid deliveryPointId, Guid submissionId, RejectQueuedSubmissionRequest request, CancellationToken ct) =>
        await queue.RejectAsync(deliveryPointId, submissionId, request, ct) is { } error ? Problem(error) : NoContent();
}
