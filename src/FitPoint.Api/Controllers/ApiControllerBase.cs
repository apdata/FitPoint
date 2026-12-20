using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Bildet einen erwarteten Fehler auf eine ProblemDetails-Antwort ab.</summary>
    protected ActionResult Problem(Error error)
    {
        if (error.Type == ErrorType.Validation && error.FieldErrors is not null)
        {
            ValidationProblemDetails validation = new(error.FieldErrors.ToDictionary(e => e.Key, e => e.Value))
            {
                Type = error.Code,
                Title = error.Message,
                Status = StatusCodes.Status400BadRequest,
            };
            return BadRequest(validation);
        }

        int status = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unprocessable => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status400BadRequest,
        };
        return Problem(type: error.Code, title: error.Message, statusCode: status);
    }
}
