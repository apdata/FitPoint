import { formatDateTime } from '@/lib/format';
import { cn } from '@/lib/utils';
import type { TransferEvent } from '@/types/api';

const eventLabels: Record<TransferEvent['type'], string> = {
  Created: 'Angelegt',
  Submitted: 'Übermittelt',
  Notified: 'Empfänger benachrichtigt',
  Forwarded: 'Weitergeleitet',
  Accepted: 'Angenommen',
  Rejected: 'Abgelehnt',
  Deleted: 'Bei FIT-Connect gelöscht',
};

/** Ereignisse aus dem Protokoll von FIT-Connect als Zeitstrahl, älteste zuerst. */
export function HistoryTimeline({ events }: { events: TransferEvent[] }) {
  if (events.length === 0) {
    return <p className="text-sm text-muted-foreground">Keine Ereignisse vorhanden.</p>;
  }

  return (
    <ol className="ml-2 border-l">
      {events.map((event, index) => (
        // Das Protokoll wächst nur am Ende, die Stelle ist also eindeutig.
        <li key={index} className="relative pb-4 pl-5 text-sm last:pb-0">
          <span
            className={cn(
              'absolute -left-[5px] top-1.5 size-2.5 rounded-full bg-primary',
              event.type === 'Accepted' && 'bg-emerald-500',
              event.type === 'Rejected' && 'bg-destructive',
            )}
          />
          <p className="font-medium">{eventLabels[event.type]}</p>
          <p className="break-all text-xs text-muted-foreground">
            {formatDateTime(event.time)}
            {event.issuer && ` · ${event.issuer}`}
          </p>
          {event.problems.map((problem) => (
            <p key={problem} className="mt-1 text-xs">
              {problem}
            </p>
          ))}
        </li>
      ))}
    </ol>
  );
}

/** Aktueller Status: das jüngste Ereignis des Protokolls. */
export function currentStatus(events: TransferEvent[]) {
  const last = events.at(-1);
  return last ? eventLabels[last.type] : '–';
}
