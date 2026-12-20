using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace FitPoint.Api.Security;

internal static class ApiTokenServiceCollectionExtensions
{
    public static IServiceCollection AddApiTokenAuthentication(this IServiceCollection services, string token)
    {
        if (token.Length < 32)
        {
            throw new ArgumentException("Das API-Token muss mindestens 32 Zeichen lang sein.", nameof(token));
        }

        services.AddAuthentication(ApiTokenAuthenticationHandler.SchemeName)
            .AddScheme<ApiTokenAuthenticationOptions, ApiTokenAuthenticationHandler>(
                ApiTokenAuthenticationHandler.SchemeName, o => o.Token = token);

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }
}
