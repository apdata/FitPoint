import {
  ArrowLeft,
  CheckCheck,
  Copy,
  Download,
  FileUp,
  Save,
  Trash2,
  WandSparkles,
} from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { ValidationResultView } from '@/features/message-types/validation-result';
import {
  useBusinessMessage,
  useDeleteBusinessMessage,
  useDuplicateBusinessMessage,
  useSaveBusinessMessage,
  useValidatePayload,
} from '@/hooks/use-business-messages';
import { useMessageTypes } from '@/hooks/use-message-types';
import { api } from '@/services/api';
import { ApiError, fieldErrors } from '@/services/api-client';
import { formatDateTime } from '@/lib/format';
import { detectFormat, downloadText, formatPayload } from '@/lib/payload-format';
import type { BusinessMessage, SaveBusinessMessage } from '@/types/api';

const empty: SaveBusinessMessage = {
  name: '',
  messageTypeId: null,
  format: 'Json',
  content: '',
  originalFileName: null,
};

/** Neue Fachnachricht (`/message-types/new`) oder bestehende bearbeiten (`/message-types/:id`). */
export function BusinessMessagePage() {
  const { id } = useParams();
  const isNew = id === undefined || id === 'new';
  const existing = useBusinessMessage(isNew ? undefined : id);

  if (!isNew && existing.isPending) return <LoadingOverlay />;
  if (!isNew && existing.error) return <ErrorDisplay error={existing.error} />;
  return <Editor key={id ?? 'new'} message={isNew ? null : (existing.data ?? null)} />;
}

function Editor({ message }: { message: BusinessMessage | null }) {
  const navigate = useNavigate();
  const types = useMessageTypes();
  const save = useSaveBusinessMessage();
  const duplicate = useDuplicateBusinessMessage();
  const remove = useDeleteBusinessMessage();
  const validate = useValidatePayload();
  const fileInput = useRef<HTMLInputElement>(null);
  const [confirmDelete, setConfirmDelete] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);
  const [form, setForm] = useState<SaveBusinessMessage>(
    message
      ? {
          name: message.name,
          messageTypeId: message.messageTypeId,
          format: message.format,
          content: message.content,
          originalFileName: null,
        }
      : empty,
  );
  const [saved, setSaved] = useState(form);
  const dirty = JSON.stringify(form) !== JSON.stringify(saved);
  const err = save.error;

  // Prüfergebnis passt nach einer Änderung nicht mehr zum Inhalt.
  const { reset } = validate;
  useEffect(() => reset(), [form.content, form.format, form.messageTypeId, reset]);

  const selectType = (typeId: string) => {
    const type = types.data?.find((t) => t.id === typeId);
    setForm({ ...form, messageTypeId: typeId || null, format: type?.format ?? form.format });
  };

  const loadFile = async (file: File) => {
    const content = await file.text();
    setForm({
      ...form,
      name: form.name || file.name.replace(/\.(json|xml)$/i, ''),
      format: detectFormat(file.name, content),
      content,
      originalFileName: message ? null : file.name, // Original nur beim ersten Import
    });
    setNotice(
      message
        ? `Inhalt aus „${file.name}“ geladen. Das ursprünglich importierte Original bleibt unverändert.`
        : `Inhalt aus „${file.name}“ geladen; er wird beim Speichern zusätzlich als Original abgelegt.`,
    );
  };

  const format = () => {
    const result = formatPayload(form.format, form.content);
    if (result.ok) {
      setForm({ ...form, content: result.text });
      setNotice(null);
    } else setNotice(result.error);
  };

  const onSave = () =>
    save.mutate(
      { id: message?.id ?? null, body: form },
      {
        onSuccess: (s) => {
          setSaved(form);
          setNotice('Gespeichert.');
          if (!message) void navigate(`/message-types/${s.id}`, { replace: true });
        },
      },
    );

  const exportOriginal = async () => {
    if (!message) return;
    const original = await api.getBusinessMessageOriginal(message.id);
    downloadText(original, message.originalFileName ?? `${message.name}-original`, message.format);
  };

  const extension = form.format === 'Xml' ? 'xml' : 'json';

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-2">
        <Link to="/message-types" className={buttonVariants({ variant: 'ghost' })}>
          <ArrowLeft />
          Zu den Fachnachrichten
        </Link>
        {message && (
          <div className="ml-auto flex gap-2">
            <Button
              variant="outline"
              disabled={duplicate.isPending}
              onClick={() =>
                duplicate.mutate(message.id, {
                  onSuccess: (copy) => void navigate(`/message-types/${copy.id}`),
                })
              }
            >
              <Copy />
              Duplizieren
            </Button>
            <Button variant="outline" onClick={() => setConfirmDelete(true)}>
              <Trash2 />
              Löschen
            </Button>
          </div>
        )}
      </div>
      {duplicate.error && <ErrorDisplay error={duplicate.error} />}
      {remove.error && <ErrorDisplay error={remove.error} />}

      <Card>
        <CardHeader>
          <CardTitle>{message ? message.name : 'Neue Fachnachricht'}</CardTitle>
          <CardDescription>
            {message
              ? `Angelegt ${formatDateTime(message.createdAt)} · geändert ${formatDateTime(message.updatedAt)}`
              : 'Inhalt eintippen, einfügen oder aus einer JSON- bzw. XML-Datei laden.'}
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-4">
          <div className="grid gap-4 md:grid-cols-3">
            <Field label="Name" htmlFor="bm-name" errors={fieldErrors(err, 'name')}>
              <Input
                id="bm-name"
                value={form.name}
                onChange={(e) => setForm({ ...form, name: e.target.value })}
              />
            </Field>
            <Field
              label="Nachrichtentyp"
              htmlFor="bm-type"
              errors={fieldErrors(err, 'messageTypeId')}
            >
              <Select
                id="bm-type"
                value={form.messageTypeId ?? ''}
                onChange={(e) => selectType(e.target.value)}
              >
                <option value="">Ohne Nachrichtentyp</option>
                {types.data?.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Format" htmlFor="bm-format" errors={fieldErrors(err, 'format')}>
              <Select
                id="bm-format"
                value={form.format}
                onChange={(e) => setForm({ ...form, format: e.target.value as 'Json' | 'Xml' })}
              >
                <option value="Json">JSON</option>
                <option value="Xml">XML</option>
              </Select>
            </Field>
          </div>

          <Field label="Inhalt" htmlFor="bm-content" errors={fieldErrors(err, 'content')}>
            <Textarea
              id="bm-content"
              value={form.content}
              onChange={(e) => setForm({ ...form, content: e.target.value })}
              spellCheck={false}
              className="min-h-[28rem] font-mono text-xs"
            />
          </Field>

          {notice && <p className="text-sm text-muted-foreground">{notice}</p>}
          {err instanceof ApiError && !err.errors && <ErrorDisplay error={err} />}
          {validate.error && <ErrorDisplay error={validate.error} />}
          {validate.data && <ValidationResultView result={validate.data} />}

          <div className="flex flex-wrap gap-2">
            <input
              ref={fileInput}
              type="file"
              accept=".json,.xml,application/json,application/xml,text/xml"
              className="hidden"
              onChange={(e) => {
                const file = e.target.files?.[0];
                e.target.value = '';
                if (file) void loadFile(file);
              }}
            />
            <Button variant="outline" onClick={() => fileInput.current?.click()}>
              <FileUp />
              Datei laden
            </Button>
            <Button variant="outline" disabled={!form.content} onClick={format}>
              <WandSparkles />
              Formatieren
            </Button>
            <Button
              variant="outline"
              disabled={!form.content || validate.isPending}
              onClick={() =>
                validate.mutate({
                  format: form.format,
                  content: form.content,
                  messageTypeId: form.messageTypeId,
                  schemaUri: null,
                })
              }
            >
              <CheckCheck />
              {validate.isPending ? 'Prüfe …' : 'Validieren'}
            </Button>
            <Button
              variant="outline"
              disabled={!form.content}
              onClick={() =>
                downloadText(
                  form.content,
                  `${form.name || 'fachnachricht'}.${extension}`,
                  form.format,
                )
              }
            >
              <Download />
              Exportieren
            </Button>
            {message?.hasOriginal && (
              <Button variant="outline" onClick={() => void exportOriginal()}>
                <Download />
                Original exportieren
              </Button>
            )}
            <Button className="ml-auto" disabled={save.isPending || !dirty} onClick={onSave}>
              <Save />
              {save.isPending ? 'Speichere …' : 'Speichern'}
            </Button>
          </div>
        </CardContent>
      </Card>

      {message && (
        <ConfirmDialog
          open={confirmDelete}
          onOpenChange={setConfirmDelete}
          title="Fachnachricht löschen?"
          description={`„${message.name}“ wird endgültig gelöscht, auch ein importiertes Original.`}
          confirmLabel="Löschen"
          onConfirm={() =>
            remove.mutate(message.id, { onSuccess: () => void navigate('/message-types') })
          }
        />
      )}
    </div>
  );
}
