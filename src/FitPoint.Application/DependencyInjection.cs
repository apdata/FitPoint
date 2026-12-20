using FitPoint.Application.Features.Settings;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FitPoint.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFitPointApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<AppSettingsValidator>(includeInternalTypes: true);
        services.AddScoped<ISettingsService, SettingsService>();
        return services;
    }
}
