namespace FitPoint.Domain.Entities;

/// <summary>
/// Entwurf einer Einreichung. Eigene Tabelle statt <see cref="Message"/>, weil Entwürfe unvollständig sein dürfen,
/// auch ohne Absender.
/// </summary>
public sealed class MessageDraft
{
    public Guid Id { get; init; }

    public required string Title { get; set; }

    /// <summary>Formularinhalt samt Anhängen als JSON.</summary>
    public required string ContentJson { get; set; }

    public int AttachmentCount { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
