import { Paperclip, RefreshCw } from 'lucide-react';
import { Link } from 'react-router';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { ResendButton } from '@/features/compose/resend-button';
import { useOutgoingMessages, useRefreshMessageStatus } from '@/hooks/use-outbox';
import { formatDateTime } from '@/lib/format';
import { messagePath } from '@/lib/message-path';
import type { MessageListItem } from '@/types/api';

/** Gesendete Einreichungen mit Zustellstatus. */
export function OutboxTable() {
  const { data, error, isPending } = useOutgoingMessages();
  const refresh = useRefreshMessageStatus();

  const columns: DataTableColumn<MessageListItem>[] = [
    { header: 'Erstellt', cell: (m) => formatDateTime(m.createdAt) },
    { header: 'Absender', cell: (m) => m.deliveryPointName },
    {
      header: 'Empfänger',
      cell: (m) => <span className="font-mono text-xs">{m.recipientDestinationId ?? '–'}</span>,
    },
    {
      header: 'Betreff / Leistung',
      cell: (m) => (
        <div>
          <div className="flex items-center gap-2">
            <Link to={messagePath(m)} className="text-primary hover:underline">
              {m.subject ?? m.messageType ?? 'Ohne Betreff'}
            </Link>
            {m.attachmentCount > 0 && (
              <span
                className="inline-flex items-center gap-0.5 text-xs text-muted-foreground"
                title={`${String(m.attachmentCount)} Anhang/Anhänge`}
              >
                <Paperclip className="size-3.5" />
                {m.attachmentCount}
              </span>
            )}
          </div>
          <div className="font-mono text-xs text-muted-foreground">{m.messageType}</div>
        </div>
      ),
    },
    {
      header: 'Status',
      cell: (m) => (
        <div className="flex flex-col gap-1">
          <MessageStatusBadge status={m.status} />
          {m.lastError && <span className="max-w-72 text-xs text-destructive">{m.lastError}</span>}
        </div>
      ),
    },
    {
      header: '',
      cell: (m) =>
        m.status === 'Failed' ? (
          <ResendButton messageId={m.id} />
        ) : (
          m.submissionId && (
            <Button
              variant="ghost"
              size="icon"
              aria-label="Status aktualisieren"
              title="Status bei FIT-Connect abfragen"
              disabled={refresh.isPending}
              onClick={() => refresh.mutate(m.id)}
            >
              <RefreshCw />
            </Button>
          )
        ),
    },
  ];

  return (
    <Card>
      <CardHeader>
        <CardTitle>Gesendet</CardTitle>
      </CardHeader>
      <CardContent className="relative flex min-h-32 flex-col gap-3">
        {(error ?? refresh.error) && <ErrorDisplay error={error ?? refresh.error} />}
        {isPending ? (
          <LoadingOverlay />
        ) : (
          <DataTable
            columns={columns}
            rows={data ?? []}
            getRowKey={(m) => m.id}
            emptyTitle="Noch nichts versendet"
          />
        )}
      </CardContent>
    </Card>
  );
}
