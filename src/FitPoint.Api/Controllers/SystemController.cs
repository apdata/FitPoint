using System.Reflection;
using Asp.Versioning;
using FitPoint.Application.Features.System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[Route("api/v{version:apiVersion}/system")]
public sealed class SystemController(
    IFitConnectModeService fitConnectMode,
    IFitConnectPackages fitConnectPackages,
    IHostEnvironment environment) : ApiControllerBase
{
    [HttpGet("info")]
    [ProducesResponseType<SystemInfoDto>(StatusCodes.Status200OK)]
    public ActionResult<SystemInfoDto> GetInfo() => Ok(CreateInfo());

    /// <summary>Schaltet zwischen Simulation und echter FIT-Connect-API um; wirkt ohne Neustart.</summary>
    [HttpPut("fit-connect-mode")]
    [ProducesResponseType<SystemInfoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SystemInfoDto>> SetFitConnectModeAsync(SetFitConnectModeRequest request, CancellationToken ct)
    {
        await fitConnectMode.SetAsync(request.Mode!.Value, ct); // durch [Required] gesetzt
        return Ok(CreateInfo());
    }

    private SystemInfoDto CreateInfo()
    {
        string version = typeof(SystemController).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unbekannt";
        return new SystemInfoDto(version.Split('+')[0], fitConnectMode.Current, environment.EnvironmentName, fitConnectPackages.All);
    }
}
