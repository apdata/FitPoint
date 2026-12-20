import { Download, Pencil, WandSparkles } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Select } from '@/components/ui/select';
import { DeliveryPointsTabs } from '@/features/delivery-points/delivery-points-tabs';
import { DestinationStatusBadge } from '@/features/delivery-points/destination-status-badge';
import { environmentLabels } from '@/features/delivery-points/labels';
import { PortalEditDialog } from '@/features/portal/portal-edit-dialog';
import { useCredentials } from '@/hooks/use-credentials';
import { useSaveDeliveryPoint } from '@/hooks/use-delivery-points';
import { usePortalDestinations } from '@/hooks/use-portal';
import type { DeliveryPointType, PortalDestination } from '@/types/api';

/** FitPoint arbeitet mit Verwaltung (A) und Onlinediensten (C), nicht mit Wirtschafts-Zustellpunkten (B). */
const importableTypes: Record<string, DeliveryPointType> = {
  A: 'Administration',
  C: 'OnlineService',
};

/** Zustellpunkte, die bei FIT-Connect zu den Zugangsdaten gehören: übernehmen und bearbeiten. */
export function PortalPage() {
  const credentials = useCredentials();
  const [chosen, setChosen] = useState('');
  const credentialId =
    chosen || (credentials.data?.length === 1 ? (credentials.data[0]?.id ?? '') : '');
  const { data, error, isFetching, refetch } = usePortalDestinations(credentialId);
  const save = useSaveDeliveryPoint();
  const [editing, setEditing] = useState<PortalDestination | null>(null);

  const takeOver = ({ destination }: PortalDestination): void => {
    const type = importableTypes[destination.type];
    if (!type) return;
    save.mutate(
      {
        id: null,
        body: {
          name: destination.name ?? destination.destinationId,
          destinationId: destination.destinationId,
          type,
          credentialId,
          isActive: true,
        },
      },
      { onSuccess: () => void refetch() },
    );
  };

  const columns: DataTableColumn<PortalDestination>[] = [
    { header: 'Name', cell: (d) => d.destination.name ?? '–' },
    {
      header: 'Destination-ID',
      cell: (d) => (
        <span className="whitespace-nowrap font-mono text-xs">{d.destination.destinationId}</span>
      ),
    },
    { header: 'Typ', cell: (d) => d.destination.type },
    { header: 'Status', cell: (d) => <DestinationStatusBadge status={d.destination.status} /> },
    {
      header: 'In FitPoint',
      cell: (d) =>
        d.deliveryPointId ? (
          <Link
            to={`/delivery-points/${d.deliveryPointId}`}
            className="text-primary hover:underline"
          >
            Öffnen
          </Link>
        ) : importableTypes[d.destination.type] ? (
          <Button variant="outline" size="sm" disabled={save.isPending} onClick={() => takeOver(d)}>
            <Download />
            Übernehmen
          </Button>
        ) : (
          <span className="text-muted-foreground">Typ nicht unterstützt</span>
        ),
    },
    {
      header: 'Aktion',
      cell: (d) => (
        <Button variant="outline" size="sm" onClick={() => setEditing(d)}>
          <Pencil />
          Bearbeiten
        </Button>
      ),
    },
  ];

  return (
    <div className="flex flex-col gap-4">
      <DeliveryPointsTabs />
      <div className="flex flex-wrap items-center gap-4">
        <Select
          aria-label="Zugangsdaten"
          className="w-80"
          value={credentialId}
          onChange={(e) => setChosen(e.target.value)}
        >
          <option value="">Zugangsdaten wählen …</option>
          {credentials.data?.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name} ({environmentLabels[c.environment]})
            </option>
          ))}
        </Select>
        <Link
          to="/delivery-points/wizard"
          className={buttonVariants({ variant: 'outline', className: 'ml-auto' })}
        >
          <WandSparkles />
          Neu anlegen mit neuen Schlüsseln
        </Link>
      </div>
      <p className="text-sm text-muted-foreground">
        Änderungen wirken sofort bei FIT-Connect. Zum Anlegen und Bearbeiten brauchen die
        Zugangsdaten Verwaltungsrecht.
      </p>
      {(error ?? save.error) && <ErrorDisplay error={error ?? save.error} />}
      <Card className="relative min-h-40">
        {isFetching && <LoadingOverlay />}
        <DataTable
          columns={columns}
          rows={error ? [] : (data ?? [])}
          getRowKey={(d) => d.destination.destinationId}
          emptyTitle={
            credentialId === '' ? 'Bitte Zugangsdaten wählen' : 'Keine Zustellpunkte gefunden'
          }
        />
      </Card>
      {editing && (
        <PortalEditDialog
          credentialId={credentialId}
          item={editing}
          onClose={() => setEditing(null)}
        />
      )}
    </div>
  );
}
