import { ArrowLeft, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { DeliveryPointForm } from '@/features/delivery-points/delivery-point-form';
import { FitConnectSection } from '@/features/delivery-points/fit-connect-section';
import { KeySection } from '@/features/delivery-points/key-section';
import { LimitsSection } from '@/features/delivery-points/limits-section';
import { QueueSection } from '@/features/delivery-points/queue-section';
import { environmentLabels } from '@/features/delivery-points/labels';
import { useDeleteDeliveryPoint, useDeliveryPoint } from '@/hooks/use-delivery-points';
import { formatDateTime } from '@/lib/format';
import type { DeliveryPointDetails } from '@/types/api';

/** Anlegen (/delivery-points/new) und Bearbeiten (/delivery-points/:id) eines Zustellpunkts. */
export function DeliveryPointPage() {
  const { id } = useParams();
  const isNew = id === undefined;
  const navigate = useNavigate();
  const { data, error, isPending } = useDeliveryPoint(id);

  const back = (
    <Link
      to="/delivery-points"
      className="flex w-fit items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
    >
      <ArrowLeft className="size-4" />
      Alle Zustellpunkte
    </Link>
  );

  if (isNew) {
    return (
      <div className="flex max-w-4xl flex-col gap-4">
        {back}
        <h2 className="text-lg font-semibold">Neuer Zustellpunkt</h2>
        <DeliveryPointForm
          deliveryPoint={null}
          onSaved={(saved) => void navigate(`/delivery-points/${saved.id}`, { replace: true })}
        />
      </div>
    );
  }

  return (
    <div className="flex max-w-4xl flex-col gap-4">
      {back}
      {error && <ErrorDisplay error={error} />}
      {isPending && (
        <div className="relative h-40">
          <LoadingOverlay />
        </div>
      )}
      {data && <DeliveryPointView key={data.id} deliveryPoint={data} />}
    </div>
  );
}

function DeliveryPointView({ deliveryPoint }: { deliveryPoint: DeliveryPointDetails }) {
  const navigate = useNavigate();
  const remove = useDeleteDeliveryPoint();
  const [confirmDelete, setConfirmDelete] = useState(false);

  return (
    <>
      <div className="flex items-center gap-3">
        <h2 className="text-lg font-semibold">{deliveryPoint.name}</h2>
        {deliveryPoint.isActive ? (
          <StatusBadge tone="success">Aktiv</StatusBadge>
        ) : (
          <StatusBadge>Inaktiv</StatusBadge>
        )}
        <Button
          variant="outline"
          size="sm"
          className="ml-auto"
          onClick={() => setConfirmDelete(true)}
        >
          <Trash2 />
          Löschen
        </Button>
      </div>
      {remove.error && <ErrorDisplay error={remove.error} />}

      <Card>
        <CardHeader>
          <CardTitle>Status</CardTitle>
        </CardHeader>
        <CardContent className="grid gap-3 text-sm md:grid-cols-3">
          <Info
            label="Umgebung"
            value={`${environmentLabels[deliveryPoint.environment]} (${deliveryPoint.credentialName})`}
          />
          <Info
            label="Letzte Synchronisierung"
            value={formatDateTime(deliveryPoint.lastSuccessfulSyncAt)}
          />
          <Info label="Angelegt" value={formatDateTime(deliveryPoint.createdAt)} />
          {deliveryPoint.lastSyncError && (
            <p className="text-destructive md:col-span-3">
              Letzter Fehler: {deliveryPoint.lastSyncError}
            </p>
          )}
        </CardContent>
      </Card>

      <FitConnectSection deliveryPoint={deliveryPoint} />

      <DeliveryPointForm deliveryPoint={deliveryPoint} onSaved={() => undefined} />

      {deliveryPoint.type === 'Administration' && <KeySection deliveryPoint={deliveryPoint} />}

      {deliveryPoint.type === 'Administration' && <QueueSection deliveryPoint={deliveryPoint} />}

      <LimitsSection deliveryPointId={deliveryPoint.id} />

      <ConfirmDialog
        open={confirmDelete}
        onOpenChange={setConfirmDelete}
        title="Zustellpunkt löschen?"
        description={`„${deliveryPoint.name}“ und seine Schlüssel werden endgültig gelöscht. Gibt es bereits Nachrichten, ist nur Deaktivieren möglich.`}
        confirmLabel="Löschen"
        onConfirm={() =>
          remove.mutate(deliveryPoint.id, {
            onSuccess: () => void navigate('/delivery-points', { replace: true }),
          })
        }
      />
    </>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className="font-medium">{value}</p>
    </div>
  );
}
