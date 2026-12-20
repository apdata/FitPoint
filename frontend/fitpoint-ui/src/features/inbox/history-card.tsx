import { History } from 'lucide-react';
import { useState } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { HistoryTimeline } from '@/features/inbox/history-timeline';
import { useMessageHistory } from '@/hooks/use-inbox';

/** Zeitstrahl aller Ereignisse, die FIT-Connect zu dieser Nachricht protokolliert hat. */
export function HistoryCard({ messageId }: { messageId: string }) {
  const [requested, setRequested] = useState(false);
  const { data, error, isFetching, refetch } = useMessageHistory(messageId, requested);

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-2">
        <div>
          <CardTitle>Verlauf bei FIT-Connect</CardTitle>
          <CardDescription>
            Alle protokollierten Ereignisse dieser Nachricht, älteste zuerst.
          </CardDescription>
        </div>
        <Button
          variant="outline"
          disabled={isFetching}
          onClick={() => (requested ? void refetch() : setRequested(true))}
        >
          <History />
          {isFetching ? 'Rufe ab …' : 'Verlauf abrufen'}
        </Button>
      </CardHeader>
      {(error ?? data) && (
        <CardContent>
          {error && <ErrorDisplay error={error} />}
          {data && <HistoryTimeline events={data} />}
        </CardContent>
      )}
    </Card>
  );
}
