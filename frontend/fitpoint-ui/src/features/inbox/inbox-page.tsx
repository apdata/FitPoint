import { Download, Paperclip, Reply } from 'lucide-react';
import { useDeferredValue, useState } from 'react';
import { Link } from 'react-router';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { SearchInput } from '@/components/common/search-input';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { describeSync } from '@/features/delivery-points/sync-summary';
import { useDeliveryPoints, useSyncAll } from '@/hooks/use-delivery-points';
import { useMessages, useMessageServiceTypes } from '@/hooks/use-inbox';
import { formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { MessageFilter, MessageListItem } from '@/types/api';

const columns: DataTableColumn<MessageListItem>[] = [
  {
    header: 'Eingang',
    cell: (m) => (
      <span className="flex items-center gap-2 whitespace-nowrap">
        <span
          className={cn('size-2 shrink-0 rounded-full', m.isRead ? 'bg-transparent' : 'bg-primary')}
          aria-label={m.isRead ? undefined : 'Ungelesen'}
        />
        {formatDateTime(m.transferredAt ?? m.createdAt)}
      </span>
    ),
  },
  {
    header: 'Betreff / Leistung',
    cell: (m) => (
      <Link
        to={`/inbox/${m.id}`}
        className={cn('text-primary hover:underline', !m.isRead && 'font-semibold')}
      >
        {m.kind === 'Reply' && (
          <Reply className="mr-1 inline size-3.5 align-middle" aria-label="Antwort" />
        )}
        {m.subject ?? m.messageType ?? 'Ohne Betreff'}
        {m.attachmentCount > 0 && (
          <span
            className="ml-2 inline-flex items-center gap-0.5 align-middle text-xs font-normal text-muted-foreground"
            title={`${String(m.attachmentCount)} Anhang/Anhänge`}
          >
            <Paperclip className="size-3.5" />
            {m.attachmentCount}
          </span>
        )}
        {m.messageType && m.subject !== m.messageType && (
          <span className="block font-mono text-xs font-normal text-muted-foreground">
            {m.messageType}
          </span>
        )}
      </Link>
    ),
  },
  { header: 'Zustellpunkt', cell: (m) => m.deliveryPointName },
  {
    header: 'Status',
    cell: (m) => (
      <div className="flex flex-col items-start gap-1">
        <MessageStatusBadge status={m.status} />
        {m.isAcceptable === false && (
          <span className="text-xs text-destructive">Empfangsprüfung mit Befunden</span>
        )}
        {m.lastError && <span className="text-xs text-muted-foreground">{m.lastError}</span>}
      </div>
    ),
  },
];

type View = 'active' | 'archived';

/** Statusfilter; „errors“ umfasst Fehlgeschlagene, Abgelehnte und beanstandete Einreichungen. */
const statusFilters = {
  '': 'Alle Status',
  AwaitingAcknowledgement: 'Zu bestätigen',
  Received: 'Angenommen',
  Rejected: 'Abgelehnt',
  errors: 'Fehler',
} as const;
type StatusFilter = keyof typeof statusFilters;

function toFilter(status: StatusFilter): Pick<MessageFilter, 'status' | 'errorsOnly'> {
  if (status === 'errors') return { errorsOnly: true };
  return status === '' ? {} : { status };
}

export function InboxPage() {
  const [view, setView] = useState<View>('active');
  const [search, setSearch] = useState('');
  const [deliveryPointId, setDeliveryPointId] = useState('');
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [status, setStatus] = useState<StatusFilter>('');
  const [messageType, setMessageType] = useState('');
  const serviceTypes = useMessageServiceTypes();
  const deferredSearch = useDeferredValue(search.trim());
  const deliveryPoints = useDeliveryPoints('', true);
  const syncAll = useSyncAll();
  const { data, error, isPending } = useMessages({
    direction: 'Incoming',
    archived: view === 'archived',
    search: deferredSearch || undefined,
    deliveryPointId: deliveryPointId || undefined,
    unreadOnly,
    messageType: messageType || undefined,
    ...toFilter(status),
  });

  return (
    <div className="flex flex-col gap-4">
      <nav className="flex gap-1 border-b">
        {(['active', 'archived'] as const).map((v) => (
          <button
            key={v}
            type="button"
            onClick={() => setView(v)}
            className={cn(
              '-mb-px border-b-2 px-4 py-2 text-sm font-medium',
              view === v
                ? 'border-primary text-foreground'
                : 'border-transparent text-muted-foreground hover:text-foreground',
            )}
          >
            {v === 'active' ? 'Eingang' : 'Archiv'}
          </button>
        ))}
      </nav>

      <div className="flex flex-wrap items-center gap-4">
        <div className="w-80">
          <SearchInput
            value={search}
            onValueChange={setSearch}
            placeholder="Betreff, Leistung oder Submission-ID"
          />
        </div>
        <div className="w-64">
          <Select
            aria-label="Zustellpunkt"
            value={deliveryPointId}
            onChange={(e) => setDeliveryPointId(e.target.value)}
          >
            <option value="">Alle Zustellpunkte</option>
            {deliveryPoints.data?.map((d) => (
              <option key={d.id} value={d.id}>
                {d.name}
              </option>
            ))}
          </Select>
        </div>
        <div className="w-44">
          <Select
            aria-label="Status"
            value={status}
            onChange={(e) => setStatus(e.target.value as StatusFilter)} // Optionen aus statusFilters
          >
            {Object.entries(statusFilters).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </Select>
        </div>
        <div className="w-72">
          <Select
            aria-label="Nachrichtentyp"
            value={messageType}
            onChange={(e) => setMessageType(e.target.value)}
          >
            <option value="">Alle Nachrichtentypen</option>
            {serviceTypes.data?.map((t) => (
              <option key={t} value={t}>
                {t}
              </option>
            ))}
          </Select>
        </div>
        <div className="flex items-center gap-2">
          <Switch id="unread" checked={unreadOnly} onCheckedChange={setUnreadOnly} />
          <Label htmlFor="unread">Nur ungelesene</Label>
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
      </div>

      {syncAll.data && (
        <p className="text-sm text-muted-foreground">
          {syncAll.data.deliveryPoints.length === 0
            ? 'Kein aktiver Zustellpunkt.'
            : syncAll.data.deliveryPoints
                .map((d) => `${d.name}: ${d.success ? describeSync(d) : (d.error ?? 'Fehler')}`)
                .join(' · ')}
        </p>
      )}
      {syncAll.error && <ErrorDisplay error={syncAll.error} />}
      {error && <ErrorDisplay error={error} />}

      <Card className="relative">
        {isPending && <LoadingOverlay />}
        {data && (
          <DataTable
            columns={columns}
            rows={data}
            getRowKey={(m) => m.id}
            emptyTitle={
              view === 'archived' ? 'Keine archivierten Nachrichten' : 'Keine Nachrichten'
            }
          />
        )}
      </Card>
    </div>
  );
}
