using Asp.Versioning;
using FitPoint.Application.Features.Settings;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[Route("api/v{version:apiVersion}/settings")]
public sealed class SettingsController(ISettingsService settings) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<AppSettingsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AppSettingsDto>> GetAsync(CancellationToken ct) =>
        Ok(await settings.GetAsync(ct));

    [HttpPut]
    [ProducesResponseType<AppSettingsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AppSettingsDto>> UpdateAsync(AppSettingsDto request, CancellationToken ct)
    {
        Result<AppSettingsDto> result = await settings.UpdateAsync(request, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }
}
