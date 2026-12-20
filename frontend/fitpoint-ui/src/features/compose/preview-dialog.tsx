import { Paperclip, Send } from 'lucide-react';
import type { ReactNode } from 'react';
import { ConnectionBadge } from '@/components/common/connection-badge';
import { PayloadView } from '@/components/common/payload-view';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { formatSize } from '@/lib/files';
import { FIT_CONNECT_CHANNEL, describeChannel } from '@/lib/reply-channels';
import type { FitConnectEnvironment, SendMessage } from '@/types/api';

interface PreviewDialogProps {
  message: SendMessage;
  senderName: string;
  /** Umgebung des Absenders; fehlt ohne Absender. */
  environment: FitConnectEnvironment | undefined;
  /** Name des Empfängers, wenn bekannt. */
  recipientName: string | null;
  files: File[];
  canSend: boolean;
  onClose: () => void;
  onSend: () => void;
}

/** Zeigt, was übertragen wird, bevor es gesendet wird. */
export function PreviewDialog({
  message,
  senderName,
  environment,
  recipientName,
  files,
  canSend,
  onClose,
  onSend,
}: PreviewDialogProps) {
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-3xl">
        <DialogTitle>Vorschau</DialogTitle>
        <DialogDescription>Diese Angaben gehen an den Empfänger.</DialogDescription>
        <dl className="grid gap-3 text-sm sm:grid-cols-2">
          <Item label="Absender">
            {senderName || '–'}
            {environment && (
              <span className="mt-1 block">
                <ConnectionBadge environment={environment} />
              </span>
            )}
          </Item>
          <Item label="Empfänger">
            {recipientName && <span className="block">{recipientName}</span>}
            <span className="break-all font-mono text-xs">
              {message.recipientDestinationId.trim() || '–'}
            </span>
          </Item>
          <Item label="Leistung">
            {message.serviceName && <span className="block">{message.serviceName}</span>}
            <span className="break-all font-mono text-xs">{message.serviceIdentifier || '–'}</span>
          </Item>
          <Item label="Region">{message.region || '–'}</Item>
          <Item label="Schema der Fachdaten">
            <span className="break-all font-mono text-xs">{message.dataSchemaUri || '–'}</span>
          </Item>
          <Item label="Antwortkanal">
            <span className="break-all">
              {message.externalReplyChannel
                ? describeChannel(message.externalReplyChannel)
                : message.replySchemaUri
                  ? FIT_CONNECT_CHANNEL
                  : 'Keine Antworten'}
            </span>
          </Item>
        </dl>
        <div className="flex min-w-0 flex-col gap-1">
          <p className="text-xs text-muted-foreground">Fachdaten</p>
          {message.data ? (
            <PayloadView
              content={message.data}
              format={message.format}
              schemaUri={message.dataSchemaUri || null}
              className="max-h-72"
            />
          ) : (
            <p className="text-sm">Keine Fachdaten</p>
          )}
        </div>
        <div className="flex flex-col gap-1">
          <p className="text-xs text-muted-foreground">Anhänge ({files.length})</p>
          {files.map((f, i) => (
            <p key={`${f.name}-${String(i)}`} className="flex items-center gap-2 text-sm">
              <Paperclip className="size-3.5 shrink-0 text-muted-foreground" />
              <span className="truncate">{f.name}</span>
              <span className="text-xs text-muted-foreground">{formatSize(f.size)}</span>
            </p>
          ))}
        </div>
        <div className="flex justify-end gap-2">
          <Button variant="outline" onClick={onClose}>
            Zurück
          </Button>
          <Button disabled={!canSend} onClick={onSend}>
            <Send />
            Jetzt senden
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}

function Item({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-muted-foreground">{label}</dt>
      <dd>{children}</dd>
    </div>
  );
}
