using FitPoint.Application.Features.Settings;
using FitPoint.Application.Interfaces;
using Serilog.Core;
using Serilog.Events;

namespace FitPoint.Api.Logging;

internal sealed class SerilogLogLevelController(LoggingLevelSwitch levelSwitch) : ILogLevelController
{
    public void Apply(AppLogLevel level) => levelSwitch.MinimumLevel = level switch
    {
        AppLogLevel.Debug => LogEventLevel.Debug,
        AppLogLevel.Warning => LogEventLevel.Warning,
        AppLogLevel.Error => LogEventLevel.Error,
        _ => LogEventLevel.Information,
    };
}
