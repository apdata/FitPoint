namespace FitPoint.Application.Interfaces;

/// <summary>Schützt vertrauliche Werte (Client-Secrets, private Schlüssel) für die Speicherung.</summary>
public interface ISecretProtector
{
    byte[] Protect(string plaintext);

    string Unprotect(byte[] protectedData);
}
