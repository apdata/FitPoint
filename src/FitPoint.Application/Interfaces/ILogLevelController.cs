using FitPoint.Application.Features.Settings;

namespace FitPoint.Application.Interfaces;

/// <summary>Setzt das Logging-Level zur Laufzeit.</summary>
public interface ILogLevelController
{
    void Apply(AppLogLevel level);
}
