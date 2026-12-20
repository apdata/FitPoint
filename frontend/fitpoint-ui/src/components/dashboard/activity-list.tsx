import { Inbox } from 'lucide-react';
import { Link } from 'react-router';
import { EmptyState } from '@/components/common/empty-state';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { formatDateTime } from '@/lib/format';
import type { MessageStatus, MessageSummary } from '@/types/api';

interface ActivityListProps {
  title: string;
  messages: MessageSummary[];
  /** Ziel eines Eintrags, z. B. die Detailseite in der Inbox. */
  linkTo: (message: MessageSummary) => string;
}

export function ActivityList({ title, messages, linkTo }: ActivityListProps) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>{title}</CardTitle>
      </CardHeader>
      <CardContent>
        {messages.length === 0 ? (
          <EmptyState icon={Inbox} title="Keine Nachrichten vorhanden" />
        ) : (
          <ul className="divide-y">
            {messages.map((m) => (
              <li key={m.id} className="flex items-center justify-between gap-3 py-2.5">
                <div className="min-w-0">
                  <Link
                    to={linkTo(m)}
                    className="block truncate font-medium text-primary hover:underline"
                  >
                    {m.subject ?? m.messageType ?? '(ohne Betreff)'}
                  </Link>
                  <p className="truncate text-xs text-muted-foreground">
                    {m.deliveryPointName}
                    {m.messageType && m.messageType !== m.subject
                      ? ` · ${m.messageType}`
                      : ''} · {formatDateTime(m.timestamp)}
                  </p>
                </div>
                <MessageStatusBadge status={m.status as MessageStatus} />
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  );
}
