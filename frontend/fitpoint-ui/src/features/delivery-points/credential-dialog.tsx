import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { environmentLabels } from '@/features/delivery-points/labels';
import { useSaveCredential } from '@/hooks/use-credentials';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { Credential, FitConnectEnvironment, SaveCredential } from '@/types/api';

interface CredentialDialogProps {
  credential: Credential | null;
  onClose: () => void;
}

/** Legt Zugangsdaten an oder ändert sie. Beim Ändern bleibt ein leeres Secret unverändert. */
export function CredentialDialog({ credential, onClose }: CredentialDialogProps) {
  const [form, setForm] = useState<SaveCredential>({
    name: credential?.name ?? '',
    environment: credential?.environment ?? 'Test',
    clientId: credential?.clientId ?? '',
    clientSecret: '',
  });
  const save = useSaveCredential();
  const err = save.error;

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    const body = {
      ...form,
      clientSecret: form.clientSecret ? form.clientSecret : null,
    };
    save.mutate({ id: credential?.id ?? null, body }, { onSuccess: onClose });
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        <DialogTitle>{credential ? 'Zugangsdaten bearbeiten' : 'Neue Zugangsdaten'}</DialogTitle>
        <DialogDescription>Client-ID und Secret gelten nur in ihrer Umgebung.</DialogDescription>
        <form onSubmit={onSubmit} className="flex flex-col gap-4">
          <Field label="Name" htmlFor="cred-name" errors={fieldErrors(err, 'name')}>
            <Input
              id="cred-name"
              value={form.name}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
              autoFocus
            />
          </Field>
          <Field label="Umgebung" htmlFor="cred-env" errors={fieldErrors(err, 'environment')}>
            <Select
              id="cred-env"
              value={form.environment}
              onChange={
                (e) =>
                  setForm({
                    ...form,
                    environment: e.target.value as FitConnectEnvironment,
                  }) // Optionen begrenzt
              }
            >
              {Object.entries(environmentLabels).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Client-ID" htmlFor="cred-client" errors={fieldErrors(err, 'clientId')}>
            <Input
              id="cred-client"
              value={form.clientId}
              onChange={(e) => setForm({ ...form, clientId: e.target.value })}
            />
          </Field>
          <Field
            label={credential ? 'Client-Secret (leer lassen = unverändert)' : 'Client-Secret'}
            htmlFor="cred-secret"
            errors={fieldErrors(err, 'clientSecret')}
          >
            <Input
              id="cred-secret"
              type="password"
              autoComplete="off"
              value={form.clientSecret ?? ''}
              onChange={(e) => setForm({ ...form, clientSecret: e.target.value })}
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
