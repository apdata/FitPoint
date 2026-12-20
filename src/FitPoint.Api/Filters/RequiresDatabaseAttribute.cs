using FitPoint.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace FitPoint.Api.Filters;

/// <summary>
/// Liefert 409 "database-not-configured", solange keine Datenbank bereit ist.
/// Als Resource-Filter läuft er vor der Controller-Erzeugung, also bevor ein DbContext entsteht.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class RequiresDatabaseAttribute : Attribute, IResourceFilter
{
    public const string ProblemType = "database-not-configured";

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        IDatabaseLocation location = context.HttpContext.RequestServices.GetRequiredService<IDatabaseLocation>();
        if (location.IsReady)
        {
            return;
        }

        context.Result = new ObjectResult(new ProblemDetails
        {
            Type = ProblemType,
            Title = "Keine Datenbank eingerichtet",
            Detail = "Bitte zuerst eine SQLite-Datenbank erstellen oder öffnen.",
            Status = StatusCodes.Status409Conflict,
        })
        { StatusCode = StatusCodes.Status409Conflict };
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
