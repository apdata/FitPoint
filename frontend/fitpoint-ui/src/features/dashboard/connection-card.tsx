import { StatusBadge, type StatusTone } from '@/components/common/status-badge';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { formatDateTime } from '@/lib/format';
import type { ConnectionStatus, DashboardSummary } from '@/types/api';

const statusText: Record<ConnectionStatus, { label: string; tone: StatusTone }> = {
  NotConfigured: { label: 'Nicht konfiguriert', tone: 'neutral' },
  Connected: { label: 'Verbunden', tone: 'success' },
  Error: { label: 'Fehler', tone: 'danger' },
};

interface ConnectionCardProps {
  connection: DashboardSummary['connection'];
  lastSyncAt: string | null;
}

export function ConnectionCard({ connection, lastSyncAt }: ConnectionCardProps) {
  const status = statusText[connection.status];
  return (
    <Card>
      <CardHeader>
        <CardTitle>Verbindung</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-3 text-sm">
        <div className="flex items-center justify-between">
          <span className="text-muted-foreground">Status</span>
          <StatusBadge tone={status.tone}>{status.label}</StatusBadge>
        </div>
        <div className="flex items-center justify-between">
          <span className="text-muted-foreground">Modus</span>
          <span>{connection.mode === 'Mock' ? 'Mock (Simulation)' : 'Echte Verbindung'}</span>
        </div>
        <div className="flex items-center justify-between">
          <span className="text-muted-foreground">Letzte Synchronisierung</span>
          <span>{lastSyncAt ? formatDateTime(lastSyncAt) : 'noch nie'}</span>
        </div>
        {connection.message && <p className="text-muted-foreground">{connection.message}</p>}
      </CardContent>
    </Card>
  );
}
