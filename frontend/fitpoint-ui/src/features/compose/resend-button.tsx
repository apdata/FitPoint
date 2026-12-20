import { RotateCw } from 'lucide-react';
import { useState } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { useResendMessage } from '@/hooks/use-outbox';

/** Überträgt eine fehlgeschlagene Nachricht nach Rückfrage noch einmal. */
export function ResendButton({ messageId }: { messageId: string }) {
  const resend = useResendMessage();
  const [open, setOpen] = useState(false);

  return (
    <div className="flex flex-col items-start gap-2">
      <Button variant="outline" size="sm" disabled={resend.isPending} onClick={() => setOpen(true)}>
        <RotateCw />
        {resend.isPending ? 'Sende …' : 'Erneut senden'}
      </Button>
      {resend.error && <ErrorDisplay error={resend.error} />}
      <ConfirmDialog
        open={open}
        onOpenChange={setOpen}
        title="Nachricht erneut senden?"
        description="Fachdaten und Anhänge werden unverändert noch einmal übertragen. Nach einer Zeitüberschreitung kann die erste Übertragung trotzdem angekommen sein; der Empfänger hätte sie dann doppelt."
        confirmLabel="Erneut senden"
        onConfirm={() => resend.mutate(messageId)}
      />
    </div>
  );
}
