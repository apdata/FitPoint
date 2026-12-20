using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Sync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/sync")]
public sealed class SyncController(ISyncService sync) : ApiControllerBase
{
    /// <summary>Ruft neue Einreichungen aller aktiven Verwaltungs-Zustellpunkte ab.</summary>
    [HttpPost]
    [ProducesResponseType<SyncResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncResultDto>> SyncAllAsync(CancellationToken ct) => Ok(await sync.SyncAllAsync(ct));
}
