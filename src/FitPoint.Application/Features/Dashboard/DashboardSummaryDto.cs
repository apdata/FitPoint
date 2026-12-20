namespace FitPoint.Application.Features.Dashboard;

public sealed record DashboardSummaryDto(
    int UnreadCount,
    int ReceivedCount,
    int SentCount,
    int FailedCount,
    int AwaitingAcknowledgementCount,
    int DeliveryPointCount,
    DateTimeOffset? LastSyncAt,
    ConnectionStatusDto Connection,
    IReadOnlyList<MessageSummaryDto> RecentIncoming,
    IReadOnlyList<MessageSummaryDto> RecentOutgoing,
    IReadOnlyList<SystemNoticeDto> Notices);
