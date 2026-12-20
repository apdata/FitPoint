using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Messages;

/// <summary>Filter für die Nachrichtenliste. Nicht gesetzte Werte filtern nicht.</summary>
/// <param name="Search">Betreff, Leistung oder Zustellpunkt; eine vollständige GUID sucht nach Submission- oder Case-ID.</param>
/// <param name="Archived">true: nur archivierte, false: nur nicht archivierte, null: alle.</param>
/// <param name="MessageType">Leistungs-URN, exakt.</param>
/// <param name="ErrorsOnly">Nur fehlgeschlagene, abgelehnte, mit Fehler vermerkte oder bei der Empfangsprüfung beanstandete.</param>
public sealed record MessageQuery(
    MessageDirection? Direction = null,
    Guid? DeliveryPointId = null,
    string? Search = null,
    bool UnreadOnly = false,
    bool? Archived = null,
    int Limit = 100,
    MessageStatus? Status = null,
    string? MessageType = null,
    bool ErrorsOnly = false);
