namespace FitPoint.Application.Features.FitConnect;

/// <summary>Gebiet aus dem Verzeichnis von FIT-Connect, z. B. eine Gemeinde.</summary>
public sealed record AreaDto(string Id, string Name, string? Type);

/// <param name="Address">Anschrift in einer Zeile, falls das Verzeichnis eine nennt.</param>
public sealed record RecipientMatchDto(Guid DestinationId, string Name, string? Address);

/// <param name="Discarded">Anzahl der Treffer, deren Signatur nicht gültig war; an sie darf nicht gesendet werden.</param>
public sealed record RecipientSearchResultDto(IReadOnlyList<RecipientMatchDto> Recipients, int Discarded);
