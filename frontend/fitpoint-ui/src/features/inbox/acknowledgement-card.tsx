import { useState } from 'react';
import { Ban, CheckCircle2, MessageSquareWarning, TriangleAlert } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { FindingsDialog } from '@/features/inbox/findings-dialog';
import { useAcceptMessage, useRejectMessage } from '@/hooks/use-inbox';
import type { FindingType, MessageDetails } from '@/types/api';

const contentFindings: FindingType[] = [
  'DataSchemaViolation',
  'DataMalformed',
  'UnsupportedDataSchema',
  'UnsupportedService',
  'ServiceMismatch',
  'AttachmentMissing',
  'AttachmentDecryptionFailed',
  'AttachmentNotAllowed',
];

/**
 * Annahme oder Ablehnung einer gespeicherten Einreichung. Erst damit verlässt sie die Warteschlange bei
 * FIT-Connect, und der Absender erhält den Status.
 */
export function AcknowledgementCard({ message }: { message: MessageDetails }) {
  const accept = useAcceptMessage(message.id);
  const reject = useRejectMessage(message.id);
  const [dialog, setDialog] = useState<'accept' | 'reject' | null>(null);
  const close = () => setDialog(null);
  const hasFindings = message.isAcceptable === false;

  return (
    <Card className={hasFindings ? 'border-destructive/50' : 'border-amber-400/60'}>
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          {hasFindings && <TriangleAlert className="size-5 text-destructive" />}
          Abruf bestätigen
        </CardTitle>
        <CardDescription>
          Die Einreichung ist samt Anhängen in FitPoint gespeichert, liegt aber weiter in der
          Warteschlange bei FIT-Connect. Erst mit „Annehmen“ oder „Ablehnen“ wird sie dort entfernt,
          und der Absender erhält den Status.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {message.receiveReport && (
          <div className="rounded-md border bg-muted/40 p-3">
            <p className="mb-1 text-xs font-medium text-muted-foreground">
              {hasFindings
                ? 'Die Empfangsprüfung hat Fehler gefunden; eine Ablehnung wird empfohlen.'
                : 'Hinweise der Empfangsprüfung'}
            </p>
            <pre className="whitespace-pre-wrap font-mono text-xs">{message.receiveReport}</pre>
          </div>
        )}
        {accept.error && dialog === null && <ErrorDisplay error={accept.error} />}
        <div className="flex flex-wrap gap-2">
          <Button disabled={accept.isPending} onClick={() => accept.mutate([])}>
            <CheckCircle2 />
            {accept.isPending ? 'Nehme an …' : 'Annehmen'}
          </Button>
          <Button variant="outline" disabled={accept.isPending} onClick={() => setDialog('accept')}>
            <MessageSquareWarning />
            Mit Hinweisen annehmen …
          </Button>
          <Button variant="outline" disabled={accept.isPending} onClick={() => setDialog('reject')}>
            <Ban />
            Ablehnen …
          </Button>
        </div>
      </CardContent>
      {dialog === 'accept' && (
        <FindingsDialog
          title="Mit Hinweisen annehmen"
          description="Die Einreichung wird angenommen, und der Absender erhält dazu diese technischen Hinweise. Fachliche Rückfragen gehören in eine Antwort."
          types={[...contentFindings, 'TechnicalError']}
          attachments={message.attachments}
          submitLabel="Annehmen"
          pendingLabel="Nehme an …"
          isPending={accept.isPending}
          error={accept.error}
          onSubmit={(findings) => accept.mutate(findings, { onSuccess: close })}
          onClose={close}
        />
      )}
      {dialog === 'reject' && (
        <FindingsDialog
          rejecting
          title="Einreichung endgültig ablehnen?"
          description={`Die Einreichung ${message.submissionId ?? ''} wird bei FIT-Connect abgelehnt und verlässt die Warteschlange. Der Absender erhält die gewählten Gründe. Die Ablehnung lässt sich nicht rückgängig machen; die lokal gespeicherte Kopie bleibt erhalten.`}
          types={['TechnicalError', 'DecryptionFailed', 'DataDecryptionFailed', ...contentFindings]}
          attachments={message.attachments}
          hasReport={hasFindings}
          submitLabel="Endgültig ablehnen"
          pendingLabel="Lehne ab …"
          isPending={reject.isPending}
          error={reject.error}
          onSubmit={(findings, includeReport) =>
            reject.mutate({ findings, includeReport }, { onSuccess: close })
          }
          onClose={close}
        />
      )}
    </Card>
  );
}
