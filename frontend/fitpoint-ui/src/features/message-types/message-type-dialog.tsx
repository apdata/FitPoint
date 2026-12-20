import { useRef, useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { useSaveMessageType } from '@/hooks/use-message-types';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { MessageType, PayloadFormat, SaveMessageType } from '@/types/api';

interface MessageTypeDialogProps {
  messageType: MessageType | null;
  onClose: () => void;
}

/** Legt einen Nachrichtentyp an oder ändert ihn. Das Schema kommt aus einer Datei oder später von der URI. */
export function MessageTypeDialog({ messageType, onClose }: MessageTypeDialogProps) {
  const [form, setForm] = useState<SaveMessageType>({
    name: messageType?.name ?? '',
    serviceIdentifier: messageType?.serviceIdentifier ?? '',
    serviceName: messageType?.serviceName ?? '',
    format: messageType?.format ?? 'Json',
    schemaUri: messageType?.schemaUri ?? '',
    schemaContent: null,
    description: messageType?.description ?? '',
  });
  const [schemaFile, setSchemaFile] = useState<string | null>(null);
  const fileInput = useRef<HTMLInputElement>(null);
  const save = useSaveMessageType();
  const err = save.error;

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    const body: SaveMessageType = {
      ...form,
      serviceName: form.serviceName || null,
      schemaUri: form.schemaUri || null,
      description: form.description || null,
    };
    save.mutate({ id: messageType?.id ?? null, body }, { onSuccess: onClose });
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogTitle>
          {messageType ? 'Nachrichtentyp bearbeiten' : 'Neuer Nachrichtentyp'}
        </DialogTitle>
        <DialogDescription>
          Leistung, Format und Fachdatenschema. Mit hinterlegtem Schema prüft FitPoint
          Fachnachrichten auch ohne Netzverbindung.
        </DialogDescription>
        <form onSubmit={onSubmit} className="flex flex-col gap-4">
          <div className="grid gap-4 md:grid-cols-2">
            <Field label="Name" htmlFor="mt-name" errors={fieldErrors(err, 'name')}>
              <Input
                id="mt-name"
                value={form.name}
                onChange={(e) => setForm({ ...form, name: e.target.value })}
                autoFocus
              />
            </Field>
            <Field label="Format" htmlFor="mt-format" errors={fieldErrors(err, 'format')}>
              <Select
                id="mt-format"
                value={form.format}
                onChange={(e) => setForm({ ...form, format: e.target.value as PayloadFormat })}
              >
                <option value="Json">JSON (JSON Schema)</option>
                <option value="Xml">XML (XSD)</option>
              </Select>
            </Field>
          </div>
          <Field
            label="Leistung (URN)"
            htmlFor="mt-service"
            errors={fieldErrors(err, 'serviceIdentifier')}
          >
            <Input
              id="mt-service"
              className="font-mono text-xs"
              placeholder="urn:de:fim:leika:leistung:…"
              value={form.serviceIdentifier}
              onChange={(e) => setForm({ ...form, serviceIdentifier: e.target.value })}
            />
          </Field>
          <Field
            label="Name der Leistung (optional)"
            htmlFor="mt-service-name"
            errors={fieldErrors(err, 'serviceName')}
          >
            <Input
              id="mt-service-name"
              value={form.serviceName ?? ''}
              onChange={(e) => setForm({ ...form, serviceName: e.target.value })}
            />
          </Field>
          <Field
            label="Schema der Fachdaten (URI)"
            htmlFor="mt-schema"
            errors={fieldErrors(err, 'schemaUri')}
          >
            <Input
              id="mt-schema"
              className="font-mono text-xs"
              placeholder="https://schema.fim.fitko.net/…"
              value={form.schemaUri ?? ''}
              onChange={(e) => setForm({ ...form, schemaUri: e.target.value })}
            />
          </Field>
          <div className="flex flex-col gap-1">
            <div className="flex items-center gap-2">
              <input
                ref={fileInput}
                type="file"
                accept=".json,.xsd,.xml"
                className="hidden"
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  e.target.value = '';
                  if (!file) return;
                  void file.text().then((text) => {
                    setForm({ ...form, schemaContent: text });
                    setSchemaFile(file.name);
                  });
                }}
              />
              <Button type="button" variant="outline" onClick={() => fileInput.current?.click()}>
                Schema aus Datei
              </Button>
              <span className="text-sm text-muted-foreground">
                {schemaFile
                  ? `„${schemaFile}“ wird beim Speichern hinterlegt.`
                  : messageType?.hasSchema
                    ? 'Ein Schema ist hinterlegt.'
                    : 'Alternativ nach dem Speichern von der URI laden.'}
              </span>
            </div>
            {fieldErrors(err, 'schemaContent')?.map((m) => (
              <p key={m} className="text-sm text-destructive">
                {m}
              </p>
            ))}
          </div>
          <Field
            label="Beschreibung (optional)"
            htmlFor="mt-description"
            errors={fieldErrors(err, 'description')}
          >
            <Textarea
              id="mt-description"
              value={form.description ?? ''}
              onChange={(e) => setForm({ ...form, description: e.target.value })}
            />
          </Field>
          {err instanceof ApiError && !err.errors && <ErrorDisplay error={err} />}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>
              Abbrechen
            </Button>
            <Button type="submit" disabled={save.isPending}>
              Speichern
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
