import { Gauge, SendHorizontal } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import {
  useAttachmentLimits,
  useRequestLimitChange,
  useWithdrawLimitChange,
} from '@/hooks/use-attachment-limits';
import { formatSize } from '@/lib/files';
import { formatDateTime } from '@/lib/format';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { AttachmentLimit, AttachmentLimitSide, LimitSide } from '@/types/api';

const MEGABYTE = 1024 * 1024;

const sideLabels: Record<LimitSide, string> = { Receive: 'Empfang', Send: 'Versand' };

const changeLabels = {
  Pending: 'Antrag offen',
  Withdrawn: 'Antrag zurückgezogen',
  Accepted: 'Antrag angenommen',
  Rejected: 'Antrag abgelehnt',
};

function describe(limit: AttachmentLimit | null): string {
  return limit
    ? `${limit.maxCount} Dateien, je ${formatSize(limit.maxFileBytes)}, zusammen ${formatSize(limit.maxTotalBytes)}`
    : 'Nicht angegeben';
}

/** Anhangsgrenzen des Zustellpunkts bei FIT-Connect, mit Antrag auf Erhöhung. */
export function LimitsSection({ deliveryPointId }: { deliveryPointId: string }) {
  const [requested, setRequested] = useState(false);
  const { data, error, isFetching, refetch } = useAttachmentLimits(deliveryPointId, requested);
  const withdraw = useWithdrawLimitChange(deliveryPointId);
  const [editing, setEditing] = useState<LimitSide | null>(null);

  const row = (side: LimitSide, value: AttachmentLimitSide) => (
    <div key={side} className="flex flex-wrap items-center gap-3 px-3 py-2">
      <span className="w-24 font-medium">{sideLabels[side]}</span>
      <div className="min-w-0 flex-1">
        <p>{describe(value.current)}</p>
        {value.change && (
          <p className="text-xs text-muted-foreground">
            {changeLabels[value.change.status]} ({formatDateTime(value.change.receivedAt)}):{' '}
            {describe(value.change.values)}
            {value.change.decisionComment && ` – ${value.change.decisionComment}`}
          </p>
        )}
      </div>
      {value.change?.status === 'Pending' && (
        <Button
          variant="outline"
          size="sm"
          disabled={withdraw.isPending}
          onClick={() => withdraw.mutate(side)}
        >
          Antrag zurückziehen
        </Button>
      )}
      <Button variant="outline" size="sm" onClick={() => setEditing(side)}>
        Andere Grenze beantragen
      </Button>
    </div>
  );

  return (
    <Card>
      <CardHeader>
        <CardTitle>Anhangsgrenzen</CardTitle>
        <CardDescription>
          Wie viele und wie große Anhänge FIT-Connect für diesen Zustellpunkt zulässt. FitPoint
          selbst sendet zusammen höchstens 50 MB.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-3 text-sm">
        <Button
          variant="outline"
          className="w-fit"
          disabled={isFetching}
          onClick={() => (requested ? void refetch() : setRequested(true))}
        >
          <Gauge />
          {isFetching ? 'Rufe ab …' : 'Grenzen abrufen'}
        </Button>
        {(error ?? withdraw.error) && <ErrorDisplay error={error ?? withdraw.error} />}
        {data && (
          <div className="divide-y rounded-md border">
            {row('Receive', data.receive)}
            {row('Send', data.send)}
            <p className="px-3 py-2 text-xs text-muted-foreground">
              Höchstgrenze von FIT-Connect: {describe(data.platform)}
            </p>
          </div>
        )}
      </CardContent>
      {editing && data && (
        <LimitChangeDialog
          deliveryPointId={deliveryPointId}
          side={editing}
          current={(editing === 'Receive' ? data.receive : data.send).current}
          onClose={() => setEditing(null)}
        />
      )}
    </Card>
  );
}

interface LimitChangeDialogProps {
  deliveryPointId: string;
  side: LimitSide;
  current: AttachmentLimit | null;
  onClose: () => void;
}

function LimitChangeDialog({ deliveryPointId, side, current, onClose }: LimitChangeDialogProps) {
  const request = useRequestLimitChange(deliveryPointId);
  const err = request.error;
  const toMegabytes = (bytes: number | undefined) => String(Math.round((bytes ?? 0) / MEGABYTE));
  const [count, setCount] = useState(String(current?.maxCount ?? ''));
  const [file, setFile] = useState(toMegabytes(current?.maxFileBytes));
  const [total, setTotal] = useState(toMegabytes(current?.maxTotalBytes));
  const [reason, setReason] = useState('');
  const [email, setEmail] = useState('');

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    request.mutate(
      {
        side,
        maxCount: Math.trunc(Number(count)),
        maxFileBytes: Math.round(Number(file) * MEGABYTE),
        maxTotalBytes: Math.round(Number(total) * MEGABYTE),
        reason,
        contactEmail: email.trim() || null,
      },
      { onSuccess: onClose },
    );
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        <DialogTitle>Andere Grenze für den {sideLabels[side]} beantragen</DialogTitle>
        <DialogDescription>
          Der Antrag geht an FIT-Connect und wird dort geprüft. Ein offener Antrag wird ersetzt.
        </DialogDescription>
        <form onSubmit={onSubmit} className="mt-4 flex flex-col gap-4">
          <Field label="Anzahl der Anhänge" htmlFor="l-count" errors={fieldErrors(err, 'maxCount')}>
            <Input
              id="l-count"
              type="number"
              min={1}
              value={count}
              onChange={(e) => setCount(e.target.value)}
            />
          </Field>
          <Field
            label="Größe je Anhang (MB)"
            htmlFor="l-file"
            errors={fieldErrors(err, 'maxFileBytes')}
          >
            <Input
              id="l-file"
              type="number"
              min={1}
              value={file}
              onChange={(e) => setFile(e.target.value)}
            />
          </Field>
          <Field
            label="Größe aller Anhänge (MB)"
            htmlFor="l-total"
            errors={fieldErrors(err, 'maxTotalBytes')}
          >
            <Input
              id="l-total"
              type="number"
              min={1}
              value={total}
              onChange={(e) => setTotal(e.target.value)}
            />
          </Field>
          <Field label="Begründung" htmlFor="l-reason" errors={fieldErrors(err, 'reason')}>
            <Input id="l-reason" value={reason} onChange={(e) => setReason(e.target.value)} />
          </Field>
          <Field
            label="E-Mail für die Entscheidung (optional)"
            htmlFor="l-email"
            errors={fieldErrors(err, 'contactEmail')}
          >
            <Input id="l-email" value={email} onChange={(e) => setEmail(e.target.value)} />
          </Field>
          {err && !(err instanceof ApiError && err.errors) && <ErrorDisplay error={err} />}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>
              Abbrechen
            </Button>
            <Button type="submit" disabled={request.isPending}>
              <SendHorizontal />
              {request.isPending ? 'Sende …' : 'Antrag senden'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
