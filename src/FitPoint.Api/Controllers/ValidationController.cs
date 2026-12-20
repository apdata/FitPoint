using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Validation;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/validation")]
public sealed class ValidationController(IPayloadValidationService validation) : ApiControllerBase
{
    /// <summary>Prüft Fachdaten auf Syntax und gegen das Schema; das Ergebnis ist auch bei Fehlern 200.</summary>
    [HttpPost]
    [RequestSizeLimit(12_000_000)]
    [ProducesResponseType<PayloadValidationResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayloadValidationResultDto>> ValidateAsync(ValidatePayloadRequest request, CancellationToken ct)
    {
        Result<PayloadValidationResultDto> result = await validation.ValidateAsync(request, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }
}
