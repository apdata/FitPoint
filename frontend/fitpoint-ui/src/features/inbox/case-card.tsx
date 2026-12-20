import { ArrowDownLeft, ArrowUpRight } from 'lucide-react';
import { Link } from 'react-router';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { useCaseMessages } from '@/hooks/use-inbox';
import { formatDateTime } from '@/lib/format';
import { messagePath } from '@/lib/message-path';
import { cn } from '@/lib/utils';
import type { MessageDetails } from '@/types/api';

/** Verlauf des Vorgangs; erscheint erst, wenn es mehr als diese eine Nachricht gibt. */
export function CaseCard({ message }: { message: MessageDetails }) {
  const { data } = useCaseMessages(message.caseId);
  if (!data || data.length < 2) return null;

  return (
    <Card>
      <CardHeader>
        <CardTitle>Vorgang</CardTitle>
        <CardDescription>Alle Nachrichten mit dieser Case-ID, älteste zuerst.</CardDescription>
      </CardHeader>
      <CardContent>
        <ol className="divide-y rounded-md border">
          {data.map((m) => (
            <li
              key={m.id}
              className={cn(
                'flex flex-wrap items-center gap-3 px-3 py-2 text-sm',
                m.id === message.id && 'bg-accent/50',
              )}
            >
              {m.direction === 'Incoming' ? (
                <ArrowDownLeft className="size-4 text-muted-foreground" aria-label="Eingegangen" />
              ) : (
                <ArrowUpRight className="size-4 text-muted-foreground" aria-label="Gesendet" />
              )}
              <span className="min-w-0 flex-1 truncate">
                {m.id === message.id ? (
                  <span className="font-medium">{m.subject ?? m.messageType}</span>
                ) : (
                  <Link to={messagePath(m)} className="text-primary hover:underline">
                    {m.subject ?? m.messageType ?? 'Ohne Betreff'}
                  </Link>
                )}
                <span className="ml-2 text-xs text-muted-foreground">{m.deliveryPointName}</span>
              </span>
              <span className="text-xs text-muted-foreground">
                {formatDateTime(m.transferredAt ?? m.createdAt)}
              </span>
              <MessageStatusBadge status={m.status} />
            </li>
          ))}
        </ol>
      </CardContent>
    </Card>
  );
}
