import {
  Archive,
  ArchiveRestore,
  ArrowLeft,
  Copy,
  Download,
  FileArchive,
  FilePlus2,
  MailOpen,
  Paperclip,
  Trash2,
} from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { CodeView } from '@/components/common/code-view';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { PayloadView } from '@/components/common/payload-view';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { ResendButton } from '@/features/compose/resend-button';
import { AcknowledgementCard } from '@/features/inbox/acknowledgement-card';
import { CaseCard } from '@/features/inbox/case-card';
import { HistoryCard } from '@/features/inbox/history-card';
import { ReplyCard } from '@/features/inbox/reply-card';
import { useDeleteMessage, useMessage, useUpdateMessageFlags } from '@/hooks/use-inbox';
import { formatSize } from '@/lib/files';
import { formatDateTime } from '@/lib/format';
import { downloadBlob, downloadText, prettyPrint } from '@/lib/payload-format';
import { describeChannel } from '@/lib/reply-channels';
import { api } from '@/services/api';
import type { MessageAttachment, MessageDetails } from '@/types/api';

export function MessagePage() {
  const { id = '' } = useParams();
  const { data, error, isPending } = useMessage(id);
  const flags = useUpdateMessageFlags(id);
  const remove = useDeleteMessage(id);
  const navigate = useNavigate();
  const [exportError, setExportError] = useState<unknown>(null);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const markedRead = useRef(false);

  // Beim ersten Öffnen als gelesen markieren; danach entscheidet der Nutzer.
  useEffect(() => {
    if (data && !data.isRead && !markedRead.current) {
      markedRead.current = true;
      flags.mutate({ isRead: true });
    }
  }, [data, flags]);

  if (isPending) return <LoadingOverlay />;
  if (error) return <ErrorDisplay error={error} />;
  if (!data) return null;
  const incoming = data.direction === 'Incoming';

  const exportZip = async () => {
    setExportError(null);
    try {
      downloadBlob(await api.exportMessage(id), fileName(data, 'zip'));
    } catch (e) {
      setExportError(e);
    }
  };
  const listPath = incoming ? '/inbox' : '/compose';

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-2">
        <Link to={listPath} className={buttonVariants({ variant: 'ghost' })}>
          <ArrowLeft />
          {incoming ? 'Zur Inbox' : 'Zum Versand'}
        </Link>
        <div className="ml-auto flex gap-2">
          {incoming && (
            <>
              <Button
                variant="outline"
                disabled={flags.isPending}
                onClick={() => flags.mutate({ isRead: false })}
              >
                <MailOpen />
                Als ungelesen markieren
              </Button>
              <Button
                variant="outline"
                disabled={flags.isPending}
                onClick={() => flags.mutate({ isArchived: !data.isArchived })}
              >
                {data.isArchived ? <ArchiveRestore /> : <Archive />}
                {data.isArchived ? 'Wiederherstellen' : 'Archivieren'}
              </Button>
            </>
          )}
          {!incoming && data.kind === 'Submission' && data.caseId && data.submissionId && (
            <Link
              to={`/compose?vorgang=${data.id}`}
              className={buttonVariants({ variant: 'outline' })}
              title="Zum Beispiel Unterlagen nachreichen, ohne einen neuen Vorgang zu eröffnen"
            >
              <FilePlus2 />
              Weitere Einreichung
            </Link>
          )}
          <Button
            variant="outline"
            title="Fachdaten, Metadaten und Anhänge als ZIP-Datei"
            onClick={() => void exportZip()}
          >
            <FileArchive />
            Exportieren
          </Button>
          <Button
            variant="outline"
            disabled={remove.isPending || data.status === 'AwaitingAcknowledgement'}
            title={
              data.status === 'AwaitingAcknowledgement'
                ? 'Erst annehmen oder ablehnen, dann löschen'
                : undefined
            }
            onClick={() => setConfirmDelete(true)}
          >
            <Trash2 />
            Löschen
          </Button>
        </div>
      </div>
      {flags.error && <ErrorDisplay error={flags.error} />}
      {remove.error && <ErrorDisplay error={remove.error} />}
      {exportError !== null && <ErrorDisplay error={exportError} />}
      <ConfirmDialog
        open={confirmDelete}
        onOpenChange={setConfirmDelete}
        title="Nachricht löschen?"
        description={`Die Nachricht wird samt Fachdaten und Anhängen aus der lokalen Datenbank gelöscht. Bei FIT-Connect ändert sich nichts. Das lässt sich nicht rückgängig machen.${data.hasReplyKey ? ' Auch der Antwortschlüssel geht verloren: Spätere Antworten auf diese Einreichung lassen sich dann nicht mehr lesen.' : ''}`}
        confirmLabel="Löschen"
        onConfirm={() => remove.mutate(undefined, { onSuccess: () => void navigate(listPath) })}
      />

      {data.status === 'AwaitingAcknowledgement' && <AcknowledgementCard message={data} />}
      {data.acceptsReply && data.status === 'Received' && <ReplyCard message={data} />}

      <Card>
        <CardHeader>
          <CardTitle className="flex flex-wrap items-center gap-2">
            {data.subject ?? data.messageType ?? 'Ohne Betreff'}
            <MessageStatusBadge status={data.status} />
            {data.isArchived && (
              <span className="text-sm font-normal text-muted-foreground">(archiviert)</span>
            )}
          </CardTitle>
          {data.lastError && <CardDescription>{data.lastError}</CardDescription>}
          {data.status === 'Failed' && <ResendButton messageId={data.id} />}
        </CardHeader>
        <CardContent className="grid gap-4 text-sm md:grid-cols-3">
          <Info label="Zustellpunkt">
            <Link
              to={`/delivery-points/${data.deliveryPointId}`}
              className="text-primary hover:underline"
            >
              {data.deliveryPointName}
            </Link>
          </Info>
          <Info label={incoming ? 'Eingegangen bei FIT-Connect' : 'Übertragen'}>
            {formatDateTime(data.transferredAt)}
          </Info>
          <Info label="In FitPoint gespeichert">{formatDateTime(data.createdAt)}</Info>
          <Info label="Leistung" mono>
            {data.messageType ?? '–'}
          </Info>
          <Info label={data.kind === 'Reply' ? 'Reply-ID' : 'Submission-ID'} mono>
            {data.submissionId ?? '–'}
          </Info>
          <Info label="Case-ID" mono>
            {data.caseId ?? '–'}
          </Info>
          {!incoming && (
            <Info label="Empfänger (Destination-ID)" mono>
              {data.recipientDestinationId ?? '–'}
            </Info>
          )}
          {data.externalReplyChannel && (
            <Info label={incoming ? 'Antwort gewünscht über' : 'Angegebener Antwortkanal'}>
              {describeChannel(data.externalReplyChannel)}
            </Info>
          )}
          <Info label="Format">{data.format ?? '–'}</Info>
          <div className="md:col-span-2">
            <Info label="Schema der Fachdaten" mono>
              {data.dataSchemaUri ?? '–'}
            </Info>
          </div>
        </CardContent>
      </Card>

      <CaseCard message={data} />
      {data.submissionId && data.caseId && <HistoryCard messageId={data.id} />}

      <PayloadCard
        title="Fachdaten"
        description={
          incoming
            ? 'Inhalt, so wie er von FIT-Connect entschlüsselt wurde.'
            : 'Inhalt, so wie er versendet wurde.'
        }
        content={data.payload}
        format={data.format}
        fileName={fileName(data, data.format === 'Xml' ? 'xml' : 'json')}
        schemaUri={data.dataSchemaUri}
        emptyText="Keine Fachdaten gespeichert, z. B. weil die Einreichung ohne Abruf abgelehnt wurde."
      />
      {data.attachments.length > 0 && <AttachmentsCard message={data} />}
      {data.receiveReport && data.status !== 'AwaitingAcknowledgement' && (
        <Card>
          <CardHeader>
            <CardTitle>Befunde der Empfangsprüfung</CardTitle>
          </CardHeader>
          <CardContent>
            <pre className="whitespace-pre-wrap font-mono text-xs">{data.receiveReport}</pre>
          </CardContent>
        </Card>
      )}
      {data.metadataJson && (
        <PayloadCard
          title="Metadaten"
          description="FIT-Connect-Metadaten der Einreichung (Leistung, Schema, Hashwerte, Anhänge)."
          content={data.metadataJson}
          format="Json"
          fileName={fileName(data, 'metadata.json')}
          collapsed
        />
      )}
    </div>
  );
}

const purposes: Record<string, string> = {
  Attachment: 'Anhang',
  Form: 'Formular',
  Report: 'Bericht',
};

function AttachmentsCard({ message }: { message: MessageDetails }) {
  const [error, setError] = useState<unknown>(null);

  const download = async (attachment: MessageAttachment) => {
    setError(null);
    try {
      const blob = await api.getAttachment(message.id, attachment.id);
      downloadBlob(blob, attachment.fileName ?? `${attachment.attachmentId}.bin`);
    } catch (e) {
      setError(e);
    }
  };

  return (
    <Card>
      <CardHeader>
        <CardTitle className="flex items-center gap-2">
          <Paperclip className="size-4" />
          Anhänge ({message.attachments.length})
        </CardTitle>
        <CardDescription>
          {message.direction === 'Incoming'
            ? 'Entschlüsselt und unverändert in der Datenbank gespeichert. Inhalte stammen vom Absender: nur öffnen, wenn sie vertrauenswürdig sind.'
            : 'So, wie sie versendet wurden.'}
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-2">
        {error !== null && <ErrorDisplay error={error} />}
        <ul className="divide-y rounded-md border">
          {message.attachments.map((a) => (
            <li key={a.id} className="flex flex-wrap items-center gap-3 px-3 py-2 text-sm">
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">{a.fileName ?? a.attachmentId}</p>
                <p className="text-xs text-muted-foreground">
                  {[purposes[a.purpose] ?? a.purpose, a.mimeType, formatSize(a.size), a.description]
                    .filter(Boolean)
                    .join(' · ')}
                </p>
              </div>
              <Button variant="outline" size="sm" onClick={() => void download(a)}>
                <Download />
                Speichern
              </Button>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  );
}

function fileName(message: MessageDetails, extension: string): string {
  return `${message.submissionId ?? message.id}.${extension}`;
}

function Info({
  label,
  mono = false,
  children,
}: {
  label: string;
  mono?: boolean;
  children: React.ReactNode;
}) {
  return (
    <div className="min-w-0">
      <p className="text-xs text-muted-foreground">{label}</p>
      <p className={mono ? 'break-all font-mono text-xs' : 'font-medium'}>{children}</p>
    </div>
  );
}

function PayloadCard({
  title,
  description,
  content,
  format,
  fileName,
  schemaUri,
  emptyText = 'Kein Inhalt.',
  collapsed = false,
}: {
  title: string;
  description: string;
  content: string | null;
  format: MessageDetails['format'];
  fileName: string;
  /** Gesetzt bei Fachdaten: zeigt den Umschalter „Lesbar/Original“. Kopieren und Speichern nehmen immer das Original. */
  schemaUri?: string | null;
  emptyText?: string;
  collapsed?: boolean;
}) {
  const [open, setOpen] = useState(!collapsed);
  const [copied, setCopied] = useState(false);
  const text = content === null ? null : prettyPrint(content, format);

  const copy = async () => {
    if (text === null) return;
    await navigator.clipboard.writeText(text);
    setCopied(true);
    setTimeout(() => setCopied(false), 1500);
  };

  const save = () => {
    if (text === null) return;
    downloadText(text, fileName, format ?? 'Json');
  };

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-2">
        <div>
          <CardTitle>{title}</CardTitle>
          <CardDescription>{description}</CardDescription>
        </div>
        {text !== null && (
          <div className="flex gap-2">
            {collapsed && (
              <Button variant="ghost" size="sm" onClick={() => setOpen(!open)}>
                {open ? 'Ausblenden' : 'Anzeigen'}
              </Button>
            )}
            <Button variant="outline" size="sm" onClick={() => void copy()}>
              <Copy />
              {copied ? 'Kopiert' : 'Kopieren'}
            </Button>
            <Button variant="outline" size="sm" onClick={save}>
              <Download />
              Speichern
            </Button>
          </div>
        )}
      </CardHeader>
      {(open || text === null) && (
        <CardContent>
          {text === null ? (
            <p className="text-sm text-muted-foreground">{emptyText}</p>
          ) : schemaUri !== undefined && content !== null && format !== null ? (
            <PayloadView
              content={content}
              format={format}
              schemaUri={schemaUri}
              className="max-h-[32rem]"
            />
          ) : (
            <CodeView text={text} format={format} className="max-h-[32rem]" />
          )}
        </CardContent>
      )}
    </Card>
  );
}
