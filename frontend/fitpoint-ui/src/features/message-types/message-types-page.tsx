import { CloudDownload, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { MessageTypeDialog } from '@/features/message-types/message-type-dialog';
import { MessageTypesTabs } from '@/features/message-types/tabs';
import {
  useDeleteMessageType,
  useLoadMessageTypeSchema,
  useMessageTypes,
} from '@/hooks/use-message-types';
import { formatDateTime } from '@/lib/format';
import type { MessageType } from '@/types/api';

/** Liste der Nachrichtentypen; fehlende Schemas lassen sich von ihrer URI nachladen. */
export function MessageTypesPage() {
  const { data, error, isPending } = useMessageTypes();
  const loadSchema = useLoadMessageTypeSchema();
  const remove = useDeleteMessageType();
  const [editing, setEditing] = useState<MessageType | 'new' | null>(null);
  const [deleting, setDeleting] = useState<MessageType | null>(null);

  const columns: DataTableColumn<MessageType>[] = [
    {
      header: 'Name',
      cell: (t) => (
        <div>
          <p className="font-medium">{t.name}</p>
          {t.description && <p className="text-xs text-muted-foreground">{t.description}</p>}
        </div>
      ),
    },
    {
      header: 'Leistung',
      cell: (t) => (
        <div>
          {t.serviceName && <p>{t.serviceName}</p>}
          <p className="font-mono text-xs text-muted-foreground">{t.serviceIdentifier}</p>
        </div>
      ),
    },
    { header: 'Format', cell: (t) => (t.format === 'Xml' ? 'XML' : 'JSON') },
    {
      header: 'Schema',
      cell: (t) =>
        t.hasSchema ? (
          <div className="flex flex-col items-start gap-1">
            <StatusBadge tone="success">Hinterlegt</StatusBadge>
            <span className="whitespace-nowrap text-xs text-muted-foreground">
              {formatDateTime(t.schemaLoadedAt)}
            </span>
          </div>
        ) : t.schemaUri ? (
          <StatusBadge tone="warning">Nur URI</StatusBadge>
        ) : (
          <StatusBadge>Keins</StatusBadge>
        ),
    },
    { header: 'Fachnachrichten', cell: (t) => t.businessMessageCount },
    {
      header: '',
      cell: (t) => (
        <div className="flex justify-end gap-1">
          {t.schemaUri && (
            <Button
              variant="ghost"
              size="sm"
              title="Schema von der URI laden"
              disabled={loadSchema.isPending}
              onClick={() => loadSchema.mutate(t.id)}
            >
              <CloudDownload />
              Schema laden
            </Button>
          )}
          <Button variant="ghost" size="icon" title="Bearbeiten" onClick={() => setEditing(t)}>
            <Pencil />
          </Button>
          <Button variant="ghost" size="icon" title="Löschen" onClick={() => setDeleting(t)}>
            <Trash2 />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <div className="flex flex-col gap-4">
      <MessageTypesTabs />
      <div className="flex justify-end">
        <Button onClick={() => setEditing('new')}>
          <Plus />
          Neuer Nachrichtentyp
        </Button>
      </div>
      {error && <ErrorDisplay error={error} />}
      {loadSchema.error && <ErrorDisplay error={loadSchema.error} />}
      {remove.error && <ErrorDisplay error={remove.error} />}
      <Card>
        {isPending && <LoadingOverlay />}
        {data && (
          <DataTable
            columns={columns}
            rows={data}
            getRowKey={(t) => t.id}
            emptyTitle="Noch keine Nachrichtentypen"
          />
        )}
      </Card>

      {editing && (
        <MessageTypeDialog
          messageType={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
        />
      )}
      {deleting && (
        <ConfirmDialog
          open
          onOpenChange={(open) => !open && setDeleting(null)}
          title="Nachrichtentyp löschen?"
          description={`„${deleting.name}“ wird gelöscht. Gespeicherte Fachnachrichten bleiben erhalten, aber ohne Typ.`}
          confirmLabel="Löschen"
          onConfirm={() => remove.mutate(deleting.id, { onSuccess: () => setDeleting(null) })}
        />
      )}
    </div>
  );
}
