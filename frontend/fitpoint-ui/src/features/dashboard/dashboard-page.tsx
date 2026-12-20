import { Database, Inbox, MailCheck, MailOpen, Send, TriangleAlert } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { ActivityList } from '@/components/dashboard/activity-list';
import { StatCard } from '@/components/dashboard/stat-card';
import { useDashboardSummary } from '@/hooks/use-dashboard';
import { ConnectionCard } from '@/features/dashboard/connection-card';
import { NoticesCard } from '@/features/dashboard/notices-card';
import { QuickLinksCard } from '@/features/dashboard/quick-links-card';

export function DashboardPage() {
  const { data, error, isPending } = useDashboardSummary();

  if (isPending) return <LoadingOverlay />;
  if (error) return <ErrorDisplay error={error} />;

  return (
    <div className="flex flex-col gap-6">
      <div className="grid grid-cols-2 gap-4 md:grid-cols-3">
        <StatCard label="Ungelesen" value={data.unreadCount} icon={MailOpen} />
        <StatCard
          label="Zu bestätigen"
          value={data.awaitingAcknowledgementCount}
          icon={MailCheck}
        />
        <StatCard label="Empfangen" value={data.receivedCount} icon={Inbox} />
        <StatCard label="Versendet" value={data.sentCount} icon={Send} />
        <StatCard label="Fehlgeschlagen" value={data.failedCount} icon={TriangleAlert} />
        <StatCard label="Zustellpunkte" value={data.deliveryPointCount} icon={Database} />
      </div>
      {data.notices.length > 0 && <NoticesCard notices={data.notices} />}
      <div className="grid gap-4 lg:grid-cols-2">
        <ConnectionCard connection={data.connection} lastSyncAt={data.lastSyncAt} />
        <QuickLinksCard />
      </div>
      <div className="grid gap-4 lg:grid-cols-2">
        <ActivityList
          title="Letzte eingegangene"
          messages={data.recentIncoming}
          linkTo={(m) => `/inbox/${m.id}`}
        />
        <ActivityList
          title="Letzte versendete"
          messages={data.recentOutgoing}
          linkTo={(m) => `/compose/${m.id}`}
        />
      </div>
    </div>
  );
}
