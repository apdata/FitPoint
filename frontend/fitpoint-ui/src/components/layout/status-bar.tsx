import { StatusBadge, type StatusTone } from '@/components/common/status-badge';
import { useDashboardSummary } from '@/hooks/use-dashboard';
import type { ConnectionStatus } from '@/types/api';

const statusText: Record<ConnectionStatus, { label: string; tone: StatusTone }> = {
  NotConfigured: { label: 'Nicht konfiguriert', tone: 'neutral' },
  Connected: { label: 'Verbunden', tone: 'success' },
  Error: { label: 'Fehler', tone: 'danger' },
};

export function StatusBar() {
  const { data } = useDashboardSummary();
  const status = data ? statusText[data.connection.status] : null;
  const lastSync = data?.lastSyncAt ? new Date(data.lastSyncAt).toLocaleString('de-DE') : 'noch nie';

  return (
    <footer className="flex h-9 shrink-0 items-center justify-between border-t bg-card px-6 text-xs text-muted-foreground">
      <div className="flex items-center gap-2">
        <span>Verbindung:</span>
        {status ? <StatusBadge tone={status.tone}>{status.label}</StatusBadge> : <span>–</span>}
      </div>
      <span>Letzte Synchronisierung: {data ? lastSync : '–'}</span>
    </footer>
  );
}
