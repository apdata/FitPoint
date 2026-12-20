using FitPoint.Application.Common;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using FluentValidation;
using FluentValidation.Results;

namespace FitPoint.Application.Features.Settings;

internal sealed class SettingsService(
    ISettingsStore store,
    IValidator<AppSettingsDto> validator,
    ILogLevelController logLevelController) : ISettingsService
{
    public async Task<AppSettingsDto> GetAsync(CancellationToken ct)
    {
        LocalSettings settings = await store.LoadAsync(ct);
        return settings.App;
    }

    public async Task<Result<AppSettingsDto>> UpdateAsync(AppSettingsDto settings, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(settings, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Einstellungen sind ungültig.");
        }

        LocalSettings current = await store.LoadAsync(ct);
        await store.SaveAsync(current with { App = settings }, ct);
        logLevelController.Apply(settings.LogLevel);
        return settings;
    }
}
