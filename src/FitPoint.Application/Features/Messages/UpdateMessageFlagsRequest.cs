namespace FitPoint.Application.Features.Messages;

/// <summary>Setzt Gelesen- und Archiv-Markierung; nicht gesetzte Werte bleiben unverändert.</summary>
public sealed record UpdateMessageFlagsRequest(bool? IsRead, bool? IsArchived);
