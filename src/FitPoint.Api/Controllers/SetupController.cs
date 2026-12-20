using Asp.Versioning;
using FitPoint.Application.Features.Setup;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[Route("api/v{version:apiVersion}/setup")]
public sealed class SetupController(IDatabaseSetupService setup, IFileDialogService fileDialog) : ApiControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<SetupStatusDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SetupStatusDto>> GetStatusAsync(CancellationToken ct) =>
        Ok(await setup.GetStatusAsync(ct));

    /// <summary>Zuletzt geöffnete Datenbanken für die Auswahl beim Programmstart.</summary>
    [HttpGet("recent")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRecentAsync(CancellationToken ct) =>
        Ok(await setup.GetRecentAsync(ct));

    [HttpPost("browse")]
    [ProducesResponseType<BrowseDatabaseResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BrowseDatabaseResultDto>> BrowseAsync(BrowseDatabaseRequest request, CancellationToken ct) =>
        Ok(new BrowseDatabaseResultDto(await fileDialog.PickDatabaseFileAsync(request.Mode, ct)));

    [HttpPost("test")]
    [ProducesResponseType<DatabaseTestResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DatabaseTestResultDto>> TestAsync(DatabasePathRequest request, CancellationToken ct)
    {
        Result<DatabaseTestResultDto> result = await setup.TestAsync(request.Path, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpPost("create")]
    [ProducesResponseType<SetupStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SetupStatusDto>> CreateAsync(DatabasePathRequest request, CancellationToken ct)
    {
        Result<SetupStatusDto> result = await setup.CreateAsync(request.Path, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpPost("open")]
    [ProducesResponseType<SetupStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SetupStatusDto>> OpenAsync(OpenDatabaseRequest request, CancellationToken ct)
    {
        Result<SetupStatusDto> result = await setup.OpenAsync(request.Path, request.ApplyMigrations, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }
}
