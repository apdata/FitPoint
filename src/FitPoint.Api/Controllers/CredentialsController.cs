using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Credentials;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/credentials")]
public sealed class CredentialsController(ICredentialService credentials) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<CredentialDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CredentialDto>>> ListAsync(CancellationToken ct) =>
        Ok(await credentials.ListAsync(ct));

    [HttpPost]
    [ProducesResponseType<CredentialDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CredentialDto>> CreateAsync(SaveCredentialRequest request, CancellationToken ct)
    {
        Result<CredentialDto> result = await credentials.CreateAsync(request, ct);
        return result.IsSuccess ? Created($"{Request.Path}/{result.Value!.Id}", result.Value) : Problem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<CredentialDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CredentialDto>> UpdateAsync(Guid id, SaveCredentialRequest request, CancellationToken ct)
    {
        Result<CredentialDto> result = await credentials.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await credentials.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();
}
