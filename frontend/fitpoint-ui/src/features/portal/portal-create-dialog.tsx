import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { environmentLabels } from '@/features/delivery-points/labels';
import { ContactFields, emptyContact } from '@/features/portal/contact-fields';
import { useCredentials } from '@/hooks/use-credentials';
import { useCreatePortalDestination } from '@/hooks/use-portal';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { DeliveryPointDetails, KeySet, PayloadFormat } from '@/types/api';

interface PortalCreateDialogProps {
  keySet: KeySet;
  onClose: () => void;
  onCreated: (deliveryPoint: DeliveryPointDetails) => void;
}

/** Legt den Zustellpunkt mit den neuen Schlüsseln direkt bei FIT-Connect an. */
export function PortalCreateDialog({ keySet, onClose, onCreated }: PortalCreateDialogProps) {
  const credentials = useCredentials();
  const [chosen, setChosen] = useState('');
  const credentialId =
    chosen || (credentials.data?.length === 1 ? (credentials.data[0]?.id ?? '') : '');
  const create = useCreatePortalDestination(credentialId);
  const err = create.error;
  const [contact, setContact] = useState(emptyContact);
  const [form, setForm] = useState({
    name: keySet.name,
    serviceIdentifier: '',
    regions: '',
    schemaUri: '',
    replySchemaUri: '',
  });
  const [format, setFormat] = useState<PayloadFormat>('Json');
  const regions = form.regions.split(/[\s,;]+/).filter((r) => r !== '');
  // Fehler einzelner Regionen kommen als „regions[0]“.
  const regionErrors =
    fieldErrors(err, 'regions') ??
    regions.map((_, i) => fieldErrors(err, `regions[${i}]`)).find((e) => e !== undefined);

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    create.mutate(
      {
        keySetId: keySet.id,
        name: form.name,
        contact,
        serviceIdentifier: form.serviceIdentifier,
        regions,
        schemaUri: form.schemaUri.trim(),
        format,
        replySchemaUri: form.replySchemaUri.trim() || null,
      },
      { onSuccess: onCreated },
    );
  };

  const text = (key: keyof typeof form, label: string, placeholder?: string) => (
    <Field
      label={label}
      htmlFor={`pc-${key}`}
      errors={key === 'regions' ? regionErrors : fieldErrors(err, key)}
    >
      <Input
        id={`pc-${key}`}
        placeholder={placeholder}
        value={form[key]}
        onChange={(e) => setForm({ ...form, [key]: e.target.value })}
      />
    </Field>
  );

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogTitle>Direkt bei FIT-Connect anlegen</DialogTitle>
        <DialogDescription>
          Legt einen Zustellpunkt der Verwaltung (Typ A) mit einer Leistung an. Er ist danach noch
          nicht aktiv; einschalten können Sie ihn unter „Bei FIT-Connect“.
        </DialogDescription>
        <form onSubmit={onSubmit} className="mt-4 grid gap-4 md:grid-cols-2">
          <Field label="Zugangsdaten mit Verwaltungsrecht" htmlFor="pc-credential">
            <Select
              id="pc-credential"
              value={credentialId}
              onChange={(e) => setChosen(e.target.value)}
            >
              <option value="">Bitte wählen …</option>
              {credentials.data?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name} ({environmentLabels[c.environment]})
                </option>
              ))}
            </Select>
          </Field>
          {text('name', 'Name')}
          {text('serviceIdentifier', 'Leistung (URN)', 'urn:de:fim:leika:leistung:…')}
          {text('regions', 'Regionen (Regionalschlüssel)', 'z. B. DE02, DE01')}
          {text('schemaUri', 'Schema der Fachdaten (URI)')}
          <Field label="Format" htmlFor="pc-format">
            <Select
              id="pc-format"
              value={format}
              onChange={(e) => setFormat(e.target.value === 'Xml' ? 'Xml' : 'Json')}
            >
              <option value="Json">JSON</option>
              <option value="Xml">XML</option>
            </Select>
          </Field>
          {text('replySchemaUri', 'Schema für Antworten (optional)')}
          <ContactFields value={contact} error={err} onChange={setContact} />
          {err && !(err instanceof ApiError && err.errors) && (
            <div className="md:col-span-2">
              <ErrorDisplay error={err} />
            </div>
          )}
          <div className="flex justify-end gap-2 md:col-span-2">
            <Button type="button" variant="outline" onClick={onClose}>
              Abbrechen
            </Button>
            <Button type="submit" disabled={create.isPending || credentialId === ''}>
              {create.isPending ? 'Lege an …' : 'Bei FIT-Connect anlegen'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
