using FitPoint.Application.Features.Dashboard;
using FitPoint.Application.Features.System;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

internal sealed class DashboardService(FitPointDbContext db, IFitConnectModeService fitConnectMode, TimeProvider clock) : IDashboardService
{
    private const int RecentCount = 5;

    /// <summary>Zeit für Beantragung und Tausch; Zertifikate der Verwaltungs-PKI brauchen einige Wochen Vorlauf.</summary>
    private const int CertificateWarningDays = 60;

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        int unread = await db.Messages.CountAsync(m => m.Direction == MessageDirection.Incoming && !m.IsRead && !m.IsArchived, ct);
        int received = await db.Messages.CountAsync(m => m.Direction == MessageDirection.Incoming, ct);
        int sent = await db.Messages.CountAsync(
            m => m.Direction == MessageDirection.Outgoing && (m.Status == MessageStatus.Submitted || m.Status == MessageStatus.Delivered), ct);
        int failed = await db.Messages.CountAsync(m => m.Status == MessageStatus.Failed, ct);
        int awaiting = await db.Messages.CountAsync(m => m.Status == MessageStatus.AwaitingAcknowledgement, ct);
        int deliveryPoints = await db.DeliveryPoints.CountAsync(d => d.IsActive, ct);
        DateTimeOffset? lastSync = await db.DeliveryPoints.MaxAsync(d => d.LastSuccessfulSyncAt, ct);
        string? syncError = await db.DeliveryPoints
            .Where(d => d.IsActive && d.LastSyncError != null)
            .Select(d => d.Name + ": " + d.LastSyncError)
            .FirstOrDefaultAsync(ct);

        return new DashboardSummaryDto(
            unread,
            received,
            sent,
            failed,
            awaiting,
            deliveryPoints,
            lastSync,
            BuildConnectionStatus(deliveryPoints, lastSync, syncError),
            await GetRecentAsync(MessageDirection.Incoming, ct),
            await GetRecentAsync(MessageDirection.Outgoing, ct),
            [.. await GetCertificateNoticesAsync(ct), .. await GetNoticesAsync(ct)]);
    }

    private ConnectionStatusDto BuildConnectionStatus(int deliveryPoints, DateTimeOffset? lastSync, string? syncError)
    {
        FitConnectMode mode = fitConnectMode.Current;
        return (deliveryPoints, lastSync, syncError) switch
        {
            (0, _, _) => new(mode, ConnectionState.NotConfigured, "Noch kein aktiver Zustellpunkt eingerichtet."),
            (_, _, not null) => new(mode, ConnectionState.Error, syncError),
            (_, null, _) => new(mode, ConnectionState.NotConfigured, "Noch keine Synchronisierung durchgeführt."),
            _ => new(mode, ConnectionState.Connected, null),
        };
    }

    private Task<List<MessageSummaryDto>> GetRecentAsync(MessageDirection direction, CancellationToken ct) =>
        db.Messages
            .AsNoTracking()
            .Where(m => m.Direction == direction && m.Status != MessageStatus.Draft)
            .OrderByDescending(m => m.CreatedAt)
            .Take(RecentCount)
            .Select(m => new MessageSummaryDto(
                m.Id,
                m.DeliveryPoint!.Name,
                m.Subject,
                m.MessageType,
                m.Status.ToString(),
                m.TransferredAt ?? m.CreatedAt))
            .ToListAsync(ct);

    /// <summary>Eine Meldung je Zustellpunkt, für das zuerst ablaufende der beiden genutzten Zertifikate.</summary>
    private async Task<IReadOnlyList<SystemNoticeDto>> GetCertificateNoticesAsync(CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        List<DeliveryPoint> deliveryPoints = await db.DeliveryPoints
            .AsNoTracking()
            .Include(d => d.Keys)
            .Where(d => d.IsActive && d.Keys.Any())
            .ToListAsync(ct);

        List<SystemNoticeDto> notices = [];
        foreach (DeliveryPoint deliveryPoint in deliveryPoints)
        {
            // Ältere Entschlüsselungsschlüssel dürfen ablaufen; sie lesen nur noch früher Gesendetes.
            DeliveryPointKey? next = deliveryPoint.Keys
                .GroupBy(k => k.Purpose)
                .Select(g => g.MaxBy(k => k.CreatedAt)!)
                .Where(k => k.CertificateValidUntil <= now.AddDays(CertificateWarningDays))
                .MinBy(k => k.CertificateValidUntil);
            if (next?.CertificateValidUntil is not { } validUntil)
            {
                continue;
            }

            bool expired = validUntil <= now;
            notices.Add(new SystemNoticeDto(
                next.Id,
                expired ? SystemNoticeSeverity.Error : SystemNoticeSeverity.Warning,
                $"{deliveryPoint.Name}: Zertifikat {(expired ? "abgelaufen am" : "läuft ab am")} {validUntil.ToLocalTime():dd.MM.yyyy}.",
                expired ? validUntil : validUntil.AddDays(-CertificateWarningDays),
                deliveryPoint.Id));
        }

        return notices;
    }

    private Task<List<SystemNoticeDto>> GetNoticesAsync(CancellationToken ct) =>
        db.SystemNotices
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAt)
            .Take(RecentCount)
            .Select(n => new SystemNoticeDto(n.Id, n.Severity, n.Text, n.CreatedAt, null))
            .ToListAsync(ct);
}
