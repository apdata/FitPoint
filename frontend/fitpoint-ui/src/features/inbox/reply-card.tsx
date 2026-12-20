import { Reply, Send } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import {
  AttachmentList,
  FileDropArea,
  attachmentsInvalid,
} from '@/features/compose/attachment-drop-zone';
import { useSendReply } from '@/hooks/use-outbox';
import { readAttachments } from '@/lib/files';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { MessageDetails, PayloadFormat } from '@/types/api';

/** Antwort auf eine angenommene Einreichung über den Rückkanal des Absenders. */
export function ReplyCard({ message }: { message: MessageDetails }) {
  const [open, setOpen] = useState(false);

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-2">
        <div>
          <CardTitle>Antworten</CardTitle>
          <CardDescription>
            Der Absender nimmt Antworten über FIT-Connect entgegen. Die Antwort wird mit seinem
            Schlüssel verschlüsselt.
          </CardDescription>
        </div>
        {!open && (
          <Button onClick={() => setOpen(true)}>
            <Reply />
            Antworten
          </Button>
        )}
      </CardHeader>
      {open && (
        <CardContent>
          <ReplyForm message={message} onClose={() => setOpen(false)} />
        </CardContent>
      )}
    </Card>
  );
}

function ReplyForm({ message, onClose }: { message: MessageDetails; onClose: () => void }) {
  const schema = message.replySchemas[0];
  const [format, setFormat] = useState<PayloadFormat>(schema?.format ?? message.format ?? 'Json');
  const [dataSchemaUri, setDataSchemaUri] = useState(schema?.uri ?? '');
  const [data, setData] = useState('');
  const [subject, setSubject] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const [readError, setReadError] = useState<unknown>(null);
  const send = useSendReply(message.id);
  const err = send.error;
  const addFiles = (added: File[]) => setFiles((current) => [...current, ...added]);

  const onSubmit = async (e: SyntheticEvent): Promise<void> => {
    e.preventDefault();
    setReadError(null);
    try {
      const attachments = await readAttachments(files);
      send.mutate(
        { format, dataSchemaUri, data, subject: subject.trim() || null, attachments },
        { onSuccess: (sent) => sent.status !== 'Failed' && onClose() },
      );
    } catch (error) {
      setReadError(error);
    }
  };

  return (
    <form onSubmit={(e) => void onSubmit(e)}>
      <FileDropArea onFiles={addFiles} className="grid gap-4 md:grid-cols-2">
        <Field
          label="Schema der Antwort (URI)"
          htmlFor="r-schema"
          errors={fieldErrors(err, 'dataSchemaUri')}
        >
          <Input
            id="r-schema"
            className="font-mono"
            list="r-schemas"
            value={dataSchemaUri}
            onChange={(e) => setDataSchemaUri(e.target.value)}
          />
          <datalist id="r-schemas">
            {message.replySchemas.map((s) => (
              <option key={s.uri} value={s.uri} />
            ))}
          </datalist>
        </Field>
        <Field label="Format" htmlFor="r-format" errors={fieldErrors(err, 'format')}>
          <Select
            id="r-format"
            value={format}
            onChange={(e) => setFormat(e.target.value === 'Xml' ? 'Xml' : 'Json')}
          >
            <option value="Json">JSON</option>
            <option value="Xml">XML</option>
          </Select>
        </Field>
        <div className="md:col-span-2">
          <Field label="Fachdaten der Antwort" htmlFor="r-data" errors={fieldErrors(err, 'data')}>
            <Textarea
              id="r-data"
              rows={8}
              spellCheck={false}
              className="font-mono text-xs"
              value={data}
              onChange={(e) => setData(e.target.value)}
            />
          </Field>
        </div>
        <div className="md:col-span-2">
          <Field
            label="Lokaler Betreff (optional)"
            htmlFor="r-subject"
            errors={fieldErrors(err, 'subject')}
          >
            <Input id="r-subject" value={subject} onChange={(e) => setSubject(e.target.value)} />
          </Field>
        </div>
        <div className="flex flex-col gap-2 md:col-span-2">
          <p className="text-sm font-medium">Anhänge</p>
          <AttachmentList
            files={files}
            onAdd={addFiles}
            onRemove={(index) => setFiles((current) => current.filter((_, i) => i !== index))}
          />
          {readError !== null && <ErrorDisplay error={readError} />}
        </div>
        {err && !(err instanceof ApiError && err.errors) && (
          <div className="md:col-span-2">
            <ErrorDisplay error={err} />
          </div>
        )}
        {send.data?.status === 'Failed' && (
          <p className="text-sm text-destructive md:col-span-2">{send.data.lastError}</p>
        )}
        <div className="flex justify-end gap-2 md:col-span-2">
          <Button type="button" variant="outline" onClick={onClose}>
            Abbrechen
          </Button>
          <Button type="submit" disabled={send.isPending || attachmentsInvalid(files)}>
            <Send />
            {send.isPending ? 'Sende …' : 'Antwort senden'}
          </Button>
        </div>
      </FileDropArea>
    </form>
  );
}
