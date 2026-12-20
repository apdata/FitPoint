namespace FitPoint.Application.Features.FitConnect;

/// <summary>Arten technischer Befunde, die FIT-Connect dem Absender übermittelt.</summary>
public enum FindingType
{
    /// <summary>Sonstiger technischer Fehler beim Empfänger.</summary>
    TechnicalError,

    /// <summary>Die Einreichung lässt sich nicht entschlüsseln, z. B. weil sie mit einem nicht mehr vorhandenen Schlüssel verschlüsselt wurde.</summary>
    DecryptionFailed,

    DataDecryptionFailed,

    /// <summary>Die Fachdaten sind kein wohlgeformtes JSON bzw. XML.</summary>
    DataMalformed,

    DataSchemaViolation,

    UnsupportedDataSchema,

    UnsupportedService,

    ServiceMismatch,

    AttachmentDecryptionFailed,

    AttachmentMissing,

    AttachmentNotAllowed,
}

/// <summary>Befund, der dem Absender bei Annahme oder Ablehnung übermittelt wird.</summary>
/// <param name="Comment">Erläuterung für den Absender; ersetzt den Standardtext.</param>
/// <param name="AttachmentId">Betroffener Anhang; Pflicht bei Befunden zu Anhängen.</param>
public sealed record Finding(FindingType Type, string? Comment = null, Guid? AttachmentId = null);
