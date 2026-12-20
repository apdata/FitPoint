using Microsoft.AspNetCore.Authentication;

namespace FitPoint.Api.Security;

internal sealed class ApiTokenAuthenticationOptions : AuthenticationSchemeOptions
{
    public string Token { get; set; } = string.Empty;
}
