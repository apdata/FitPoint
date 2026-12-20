using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using FitPoint.Application.Interfaces;

namespace FitPoint.Infrastructure.Security;

/// <summary>
/// Schützt Secrets mit der Windows-DPAPI für den angemeldeten Benutzer.
/// Die Datenbank allein genügt daher nicht, um Secrets auf einem anderen Konto oder Rechner zu lesen.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class DpapiSecretProtector : ISecretProtector
{
    // Bindet die geschützten Daten zusätzlich an FitPoint.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("FitPoint.Secrets.v1");

    public byte[] Protect(string plaintext) =>
        ProtectedData.Protect(Encoding.UTF8.GetBytes(plaintext), Entropy, DataProtectionScope.CurrentUser);

    public string Unprotect(byte[] protectedData) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedData, Entropy, DataProtectionScope.CurrentUser));
}
