namespace FitPoint.Domain.Enums;

/// <summary>Verwendungszweck eines privaten Schlüssels (JWK) eines Zustellpunkts.</summary>
public enum KeyPurpose
{
    /// <summary>Entschlüsselt eingehende Einreichungen.</summary>
    Decryption,

    /// <summary>Signiert Annahme- und Ablehnungsereignisse (Security Event Tokens).</summary>
    Signature,
}
