import { KeyRound, Trash2 } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { useCreateKeySet, useDeleteKeySet, useKeySets } from '@/hooks/use-key-sets';
import { formatDateTime } from '@/lib/format';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { KeySet } from '@/types/api';

export function CreateKeysStep({ onSelect }: { onSelect: (keySet: KeySet) => void }) {
  const [name, setName] = useState('');
  const [organization, setOrganization] = useState('');
  const create = useCreateKeySet();
  const err = create.error;

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    create.mutate({ name, organization: organization.trim() || null }, { onSuccess: onSelect });
  };

  return (
    <>
      <OpenKeySets onSelect={onSelect} />
      <form onSubmit={onSubmit}>
        <Card>
          <CardHeader>
            <CardTitle>Neue Schlüssel</CardTitle>
            <CardDescription>
              FitPoint erzeugt einen Verschlüsselungs- und einen Signaturschlüssel (RSA, 4096 Bit)
              mit selbst signierten Zertifikaten, gültig für zwei Jahre. Die privaten Schlüssel
              bleiben verschlüsselt auf diesem Rechner.
            </CardDescription>
          </CardHeader>
          <CardContent className="grid gap-5 md:grid-cols-2">
            <Field label="Name im Zertifikat" htmlFor="k-name" errors={fieldErrors(err, 'name')}>
              <Input
                id="k-name"
                placeholder="z. B. Abfallbehörde Musterstadt"
                maxLength={40}
                value={name}
                onChange={(e) => setName(e.target.value)}
                autoFocus
              />
            </Field>
            <Field
              label="Organisation (optional)"
              htmlFor="k-org"
              errors={fieldErrors(err, 'organization')}
            >
              <Input
                id="k-org"
                maxLength={64}
                value={organization}
                onChange={(e) => setOrganization(e.target.value)}
              />
            </Field>
            <p className="rounded-md border border-amber-400/60 bg-amber-400/10 p-3 text-sm md:col-span-2">
              Selbst signierte Zertifikate sind für die Testumgebung gedacht. Für die
              Produktivumgebung verlangt FIT-Connect Zertifikate aus der Verwaltungs-PKI; solche
              Schlüssel hinterlegen Sie direkt am Zustellpunkt.
            </p>
            {err && !(err instanceof ApiError && err.errors) && (
              <div className="md:col-span-2">
                <ErrorDisplay error={err} />
              </div>
            )}
            <div className="flex justify-end md:col-span-2">
              <Button type="submit" disabled={create.isPending || name.trim() === ''}>
                <KeyRound />
                {create.isPending ? 'Erzeuge Schlüssel …' : 'Schlüssel erzeugen'}
              </Button>
            </div>
          </CardContent>
        </Card>
      </form>
    </>
  );
}

/** Früher erzeugte Schlüssel, zu denen noch kein Zustellpunkt angelegt wurde. */
function OpenKeySets({ onSelect }: { onSelect: (keySet: KeySet) => void }) {
  const { data, error } = useKeySets();
  const remove = useDeleteKeySet();
  const [deleting, setDeleting] = useState<KeySet | null>(null);

  if (error) return <ErrorDisplay error={error} />;
  if (!data || data.length === 0) return null;

  return (
    <Card>
      <CardHeader>
        <CardTitle>Begonnene Einrichtung fortsetzen</CardTitle>
        <CardDescription>Zu diesen Schlüsseln gibt es noch keinen Zustellpunkt.</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        <ul className="divide-y rounded-md border">
          {data.map((k) => (
            <li key={k.id} className="flex items-center gap-3 px-3 py-2 text-sm">
              <KeyRound className="size-4 shrink-0 text-muted-foreground" />
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">{k.name}</p>
                <p className="text-xs text-muted-foreground">
                  Erzeugt {formatDateTime(k.createdAt)}
                </p>
              </div>
              <Button variant="outline" size="sm" onClick={() => onSelect(k)}>
                Fortsetzen
              </Button>
              <Button
                variant="ghost"
                size="icon"
                aria-label={`Schlüssel „${k.name}“ löschen`}
                onClick={() => setDeleting(k)}
              >
                <Trash2 />
              </Button>
            </li>
          ))}
        </ul>
        {remove.error && <ErrorDisplay error={remove.error} />}
      </CardContent>
      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title="Schlüssel löschen?"
        description={`Die Schlüssel „${deleting?.name ?? ''}“ werden endgültig gelöscht. Sind sie schon im Portal hinterlegt, lassen sich damit verschlüsselte Einreichungen nicht mehr entschlüsseln.`}
        confirmLabel="Löschen"
        onConfirm={() => deleting && remove.mutate(deleting.id)}
      />
    </Card>
  );
}
