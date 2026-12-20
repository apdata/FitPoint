import { useState } from 'react';
import { Ban, History, ListRestart } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { FindingsDialog } from '@/features/inbox/findings-dialog';
import { HistoryTimeline, currentStatus } from '@/features/inbox/history-timeline';
import { useQueue, useQueuedHistory, useRejectQueued } from '@/hooks/use-queue';
import type { DeliveryPointDetails, QueuedSubmission } from '@/types/api';

/** Einreichungen, die bei FIT-Connect bereitliegen, mit bewusster Ablehnung einzelner Einreichungen. */
export function QueueSection({ deliveryPoint }: { deliveryPoint: DeliveryPointDetails }) {
  const [loaded, setLoaded] = useState(false);
  const [target, setTarget] = useState<QueuedSubmission | null>(null);
  const [viewed, setViewed] = useState<QueuedSubmission | null>(null);
  const queue = useQueue(deliveryPoint.id, loaded);

  return (
    <Card>
      <CardHeader>
        <CardTitle>Warteschlange bei FIT-Connect</CardTitle>
        <CardDescription>
          Einreichungen, die noch nicht angenommen oder abgelehnt wurden. „Ansehen“ zeigt Status und
          Protokoll, ohne die Einreichung abzurufen. Lässt sich eine Einreichung dauerhaft nicht
          abrufen, z. B. weil sie mit einem nicht mehr vorhandenen Schlüssel verschlüsselt wurde,
          kann sie hier bewusst abgelehnt werden.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <div>
          <Button
            variant="outline"
            disabled={queue.isFetching}
            onClick={() => (loaded ? void queue.refetch() : setLoaded(true))}
          >
            <ListRestart />
            {queue.isFetching ? 'Lade …' : 'Warteschlange anzeigen'}
          </Button>
        </div>

        {queue.error && <ErrorDisplay error={queue.error} />}

        {queue.data?.length === 0 && (
          <p className="text-sm text-muted-foreground">Die Warteschlange ist leer.</p>
        )}

        {queue.data && queue.data.length > 0 && (
          <table className="w-full text-sm">
            <thead className="text-left text-xs uppercase text-muted-foreground">
              <tr>
                <th className="py-2 pr-4 font-medium">Einreichung</th>
                <th className="py-2 pr-4 font-medium">Leistung</th>
                <th className="py-2 pr-4 font-medium">In FitPoint</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {queue.data.map((s) => (
                <tr key={s.submissionId} className="border-t align-top">
                  <td className="py-2 pr-4 font-mono text-xs">{s.submissionId}</td>
                  <td className="py-2 pr-4">
                    {s.serviceName ?? s.serviceIdentifier ?? '–'}
                    {s.serviceName &&
                      s.serviceIdentifier &&
                      s.serviceName !== s.serviceIdentifier && (
                        <div className="font-mono text-xs text-muted-foreground">
                          {s.serviceIdentifier}
                        </div>
                      )}
                  </td>
                  <td className="py-2 pr-4">
                    {s.localMessageId ? (
                      <StatusBadge tone="warning">Gespeichert, Quittung offen</StatusBadge>
                    ) : (
                      <StatusBadge tone="neutral">Nicht abgerufen</StatusBadge>
                    )}
                    {s.localError && (
                      <div className="mt-1 text-xs text-muted-foreground">{s.localError}</div>
                    )}
                  </td>
                  <td className="whitespace-nowrap py-2 text-right">
                    <Button
                      variant="outline"
                      size="sm"
                      className="mr-2"
                      onClick={() => setViewed(s)}
                    >
                      <History />
                      Ansehen
                    </Button>
                    <Button variant="outline" size="sm" onClick={() => setTarget(s)}>
                      <Ban />
                      Ablehnen
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </CardContent>

      {viewed && (
        <HistoryDialog
          deliveryPointId={deliveryPoint.id}
          submission={viewed}
          onClose={() => setViewed(null)}
        />
      )}

      {target && (
        <RejectDialog
          deliveryPointId={deliveryPoint.id}
          submission={target}
          onClose={() => setTarget(null)}
        />
      )}
    </Card>
  );
}

/** Status und Protokoll einer wartenden Einreichung, ohne sie abzurufen. */
function HistoryDialog({
  deliveryPointId,
  submission,
  onClose,
}: {
  deliveryPointId: string;
  submission: QueuedSubmission;
  onClose: () => void;
}) {
  const { data, error, isFetching } = useQueuedHistory(
    deliveryPointId,
    submission.submissionId,
    submission.caseId,
  );

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        <DialogTitle>Wartende Einreichung</DialogTitle>
        <DialogDescription>
          Status und Protokoll bei FIT-Connect. Die Einreichung wird dabei nicht abgerufen und
          bleibt in der Warteschlange; ihr Inhalt ist hier nicht sichtbar.
        </DialogDescription>
        <dl className="grid gap-3 text-sm">
          <div>
            <dt className="text-muted-foreground">Leistung</dt>
            <dd>{submission.serviceName ?? submission.serviceIdentifier ?? '–'}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">Submission-ID</dt>
            <dd className="break-all font-mono text-xs">{submission.submissionId}</dd>
          </div>
          <div>
            <dt className="text-muted-foreground">Case-ID</dt>
            <dd className="break-all font-mono text-xs">{submission.caseId}</dd>
          </div>
          {data && (
            <div>
              <dt className="text-muted-foreground">Aktueller Status</dt>
              <dd className="font-medium">{currentStatus(data)}</dd>
            </div>
          )}
        </dl>
        {isFetching && <p className="text-sm text-muted-foreground">Rufe Protokoll ab …</p>}
        {error && <ErrorDisplay error={error} />}
        {data && <HistoryTimeline events={data} />}
      </DialogContent>
    </Dialog>
  );
}

function RejectDialog({
  deliveryPointId,
  submission,
  onClose,
}: {
  deliveryPointId: string;
  submission: QueuedSubmission;
  onClose: () => void;
}) {
  const reject = useRejectQueued(deliveryPointId);

  return (
    <FindingsDialog
      rejecting
      title="Einreichung endgültig ablehnen?"
      description={`Die Einreichung ${submission.submissionId} wird bei FIT-Connect abgelehnt, ohne sie abzurufen. Der Absender erhält die gewählten Gründe. Die Ablehnung lässt sich nicht rückgängig machen; der Inhalt ist danach auch mit dem richtigen Schlüssel nicht mehr abrufbar.`}
      types={['DecryptionFailed', 'TechnicalError', 'UnsupportedService']}
      submitLabel="Endgültig ablehnen"
      pendingLabel="Lehne ab …"
      isPending={reject.isPending}
      error={reject.error}
      onSubmit={(findings) =>
        reject.mutate({ submissionId: submission.submissionId, findings }, { onSuccess: onClose })
      }
      onClose={onClose}
    />
  );
}
