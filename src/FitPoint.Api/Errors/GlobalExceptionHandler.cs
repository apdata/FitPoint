using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FitPoint.Api.Errors;

/// <summary>Protokolliert unerwartete Fehler und liefert eine ProblemDetails-Antwort ohne interne Details.</summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Anfrage {Path} wurde abgebrochen", httpContext.Request.Path);
            return true;
        }

        logger.LogError(exception, "Unerwarteter Fehler bei {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Type = "unexpected-error",
                Title = "Unerwarteter Fehler",
                Detail = "Der Vorgang konnte nicht ausgeführt werden. Details stehen im Protokoll.",
                Status = StatusCodes.Status500InternalServerError,
            },
        });
    }
}
