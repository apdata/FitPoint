using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FitPoint.Api.Security;

/// <summary>
/// Prüft das pro Programmstart erzeugte Token. So kann keine andere lokale Anwendung
/// und keine Webseite im Browser die API nutzen.
/// </summary>
internal sealed class ApiTokenAuthenticationHandler(
    IOptionsMonitor<ApiTokenAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<ApiTokenAuthenticationOptions>(options, logger, encoder)
{
    public const string SchemeName = "FitPointToken";
    public const string HeaderName = "X-FitPoint-Token";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var provided) || provided.Count != 1)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        byte[] expected = Encoding.UTF8.GetBytes(Options.Token);
        byte[] actual = Encoding.UTF8.GetBytes(provided[0] ?? string.Empty);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            return Task.FromResult(AuthenticateResult.Fail("Ungültiges API-Token."));
        }

        ClaimsIdentity identity = new([new Claim(ClaimTypes.Name, "FitPoint")], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
