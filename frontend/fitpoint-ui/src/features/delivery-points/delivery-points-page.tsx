import { Download, Plus, WandSparkles } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { SearchInput } from '@/components/common/search-input';
import { StatusBadge } from '@/components/common/status-badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { DeliveryPointsTabs } from '@/features/delivery-points/delivery-points-tabs';
import { deliveryPointTypeLabels, environmentLabels } from '@/features/delivery-points/labels';
import { describeSync } from '@/features/delivery-points/sync-summary';
import { useDeliveryPoints, useSyncAll } from '@/hooks/use-delivery-points';
import { formatDateTime } from '@/lib/format';
import type { DeliveryPointListItem, SyncResult } from '@/types/api';

const columns: DataTableColumn<DeliveryPointListItem>[] = [
  {
    header: 'Name',
    cell: (d) => (
      <Link to={`/delivery-points/${d.id}`} className="font-medium text-primary hover:underline">
        {d.name}
      </Link>
    ),
  },
  {
    header: 'Destination-ID',
    cell: (d) => <span className="whitespace-nowrap font-mono text-xs">{d.destinationId}</span>,
  },
  { header: 'Typ', cell: (d) => deliveryPointTypeLabels[d.type] },
  {
    header: 'Zugangsdaten',
    cell: (d) => `${d.credentialName} (${environmentLabels[d.environment]})`,
  },
  {
    header: 'Status',
    cell: (d) =>
      !d.isActive ? (
        <StatusBadge>Inaktiv</StatusBadge>
      ) : d.lastSyncError ? (
        <StatusBadge tone="danger">Fehler</StatusBadge>
      ) : (
        <StatusBadge tone="success">Aktiv</StatusBadge>
      ),
  },
  {
    header: 'Letzte Synchronisierung',
    cell: (d) => formatDateTime(d.lastSuccessfulSyncAt),
  },
];

/** Übersicht der hinterlegten Zustellpunkte, mit Abruf aller Nachrichten auf einmal. */
export function DeliveryPointsPage() {
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const { data, error, isPending } = useDeliveryPoints(search.trim(), includeInactive);
  const syncAll = useSyncAll();

  return (
    <div className="flex flex-col gap-4">
      <DeliveryPointsTabs />
      <div className="flex flex-wrap items-center gap-4">
        <div className="w-80">
          <SearchInput
            value={search}
            onValueChange={setSearch}
            placeholder="Name oder Destination-ID"
          />
        </div>
        <div className="flex items-center gap-2">
          <Switch id="inactive" checked={includeInactive} onCheckedChange={setIncludeInactive} />
          <Label htmlFor="inactive">Inaktive anzeigen</Label>
        </div>
        <Button
          variant="outline"
          className="ml-auto"
          disabled={syncAll.isPending}
          onClick={() => syncAll.mutate()}
        >
          <Download />
          {syncAll.isPending ? 'Rufe ab …' : 'Alle abrufen'}
        </Button>
        <Link to="/delivery-points/wizard" className={buttonVariants({ variant: 'outline' })}>
          <WandSparkles />
          Assistent mit neuen Schlüsseln
        </Link>
        <Link to="/delivery-points/new" className={buttonVariants()}>
          <Plus />
          Neuer Zustellpunkt
        </Link>
      </div>
      {(error ?? syncAll.error) && <ErrorDisplay error={error ?? syncAll.error} />}
      {syncAll.data && <SyncSummary result={syncAll.data} />}
      <Card className="relative min-h-40">
        {isPending ? (
          <LoadingOverlay />
        ) : (
          <DataTable
            columns={columns}
            rows={data ?? []}
            getRowKey={(d) => d.id}
            emptyTitle="Keine Zustellpunkte gefunden"
          />
        )}
      </Card>
    </div>
  );
}

function SyncSummary({ result }: { result: SyncResult }) {
  if (result.deliveryPoints.length === 0) {
    return <p className="text-sm text-muted-foreground">Kein aktiver Zustellpunkt zum Abrufen.</p>;
  }
  return (
    <ul className="flex flex-col gap-1 text-sm">
      {result.deliveryPoints.map((r) => (
        <li key={r.deliveryPointId} className={r.success ? undefined : 'text-destructive'}>
          <span className="font-medium">{r.name}:</span> {r.success ? describeSync(r) : r.error}
        </li>
      ))}
    </ul>
  );
}
