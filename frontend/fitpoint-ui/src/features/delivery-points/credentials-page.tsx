import { Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { CredentialDialog } from '@/features/delivery-points/credential-dialog';
import { DeliveryPointsTabs } from '@/features/delivery-points/delivery-points-tabs';
import { environmentLabels } from '@/features/delivery-points/labels';
import { useCredentials, useDeleteCredential } from '@/hooks/use-credentials';
import type { Credential } from '@/types/api';

/** Liste der Zugangsdaten. Löschen geht nur, solange kein Zustellpunkt sie verwendet. */
export function CredentialsPage() {
  const { data, error, isPending } = useCredentials();
  const remove = useDeleteCredential();
  const [editing, setEditing] = useState<Credential | 'new' | null>(null);
  const [deleting, setDeleting] = useState<Credential | null>(null);

  const columns: DataTableColumn<Credential>[] = [
    {
      header: 'Name',
      cell: (c) => <span className="font-medium">{c.name}</span>,
    },
    { header: 'Umgebung', cell: (c) => environmentLabels[c.environment] },
    {
      header: 'Client-ID',
      cell: (c) => <span className="font-mono text-xs">{c.clientId}</span>,
    },
    { header: 'Zustellpunkte', cell: (c) => c.deliveryPointCount },
    {
      header: 'Aktionen',
      cell: (c) => (
        <div className="flex gap-1">
          <Button variant="ghost" size="icon" aria-label="Bearbeiten" onClick={() => setEditing(c)}>
            <Pencil />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            aria-label="Löschen"
            disabled={c.deliveryPointCount > 0}
            title={c.deliveryPointCount > 0 ? 'Wird von Zustellpunkten verwendet' : undefined}
            onClick={() => setDeleting(c)}
          >
            <Trash2 />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div className="flex flex-col gap-4">
      <DeliveryPointsTabs />
      <div className="flex items-center justify-between">
        <p className="text-sm text-muted-foreground">
          API-Zugangsdaten (Client-ID und Secret) aus dem FIT-Connect-Self-Service-Portal. Das
          Secret wird verschlüsselt gespeichert und nie wieder angezeigt.
        </p>
        <Button onClick={() => setEditing('new')}>
          <Plus />
          Neue Zugangsdaten
        </Button>
      </div>
      {(error ?? remove.error) && <ErrorDisplay error={error ?? remove.error} />}
      <Card className="relative min-h-40">
        {isPending ? (
          <LoadingOverlay />
        ) : (
          <DataTable
            columns={columns}
            rows={data ?? []}
            getRowKey={(c) => c.id}
            emptyTitle="Noch keine Zugangsdaten hinterlegt"
          />
        )}
      </Card>
      {editing && (
        <CredentialDialog
          credential={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title="Zugangsdaten löschen?"
        description={`„${deleting?.name ?? ''}“ wird endgültig gelöscht. Das lässt sich nicht rückgängig machen.`}
        confirmLabel="Löschen"
        onConfirm={() => deleting && remove.mutate(deleting.id)}
      />
    </div>
  );
}
