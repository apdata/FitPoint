using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Settings;

public interface ISettingsService
{
    Task<AppSettingsDto> GetAsync(CancellationToken ct);

    Task<Result<AppSettingsDto>> UpdateAsync(AppSettingsDto settings, CancellationToken ct);
}
