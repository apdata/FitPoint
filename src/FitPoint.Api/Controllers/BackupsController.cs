using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Backups;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/backups")]
public sealed class BackupsController(IDatabaseBackupService backups) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<BackupOverviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BackupOverviewDto>> ListAsync(CancellationToken ct) => Ok(await backups.ListAsync(ct));

    /// <summary>Sichert die geöffnete Datenbank sofort.</summary>
    [HttpPost]
    [ProducesResponseType<BackupDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<BackupDto>> CreateAsync(CancellationToken ct)
    {
        Result<BackupDto> result = await backups.CreateAsync(automatic: false, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }
}
