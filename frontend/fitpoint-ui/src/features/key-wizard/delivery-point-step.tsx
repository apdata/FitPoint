import { Plus } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { CredentialDialog } from '@/features/delivery-points/credential-dialog';
import { environmentLabels } from '@/features/delivery-points/labels';
import { useCredentials } from '@/hooks/use-credentials';
import { useCreateDeliveryPointFromKeySet } from '@/hooks/use-key-sets';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { DeliveryPointDetails, KeySet } from '@/types/api';

interface DeliveryPointStepProps {
  keySet: KeySet;
  onBack: () => void;
  onCreated: (deliveryPoint: DeliveryPointDetails) => void;
}

const guid = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

export function DeliveryPointStep({ keySet, onBack, onCreated }: DeliveryPointStepProps) {
  const credentials = useCredentials();
  const create = useCreateDeliveryPointFromKeySet(keySet.id);
  const [name, setName] = useState(keySet.name);
  const [destinationId, setDestinationId] = useState('');
  const [credentialId, setCredentialId] = useState('');
  const [addingCredential, setAddingCredential] = useState(false);
  const err = create.error;
  // Ohne eigene Wahl gelten die einzigen vorhandenen Zugangsdaten.
  const selected =
    credentialId || (credentials.data?.length === 1 ? (credentials.data[0]?.id ?? '') : '');
  const idValid = guid.test(destinationId.trim());

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    create.mutate(
      { name, destinationId: destinationId.trim(), credentialId: selected },
      { onSuccess: onCreated },
    );
  };

  return (
    <>
      <form onSubmit={onSubmit}>
        <Card>
          <CardHeader>
            <CardTitle>Zustellpunkt erfassen</CardTitle>
            <CardDescription>
              Die Destination-ID und die Zugangsdaten (Client-ID und Secret) stehen im
              Self-Service-Portal. Beide Schlüssel werden automatisch hinterlegt.
            </CardDescription>
          </CardHeader>
          <CardContent className="grid gap-5 md:grid-cols-2">
            <Field label="Name" htmlFor="w-name" errors={fieldErrors(err, 'name')}>
              <Input id="w-name" value={name} onChange={(e) => setName(e.target.value)} />
            </Field>
            <Field
              label="Destination-ID"
              htmlFor="w-dest"
              errors={
                destinationId && !idValid
                  ? ['Das ist keine vollständige Destination-ID.']
                  : fieldErrors(err, 'destinationId')
              }
            >
              <Input
                id="w-dest"
                className="font-mono"
                placeholder="00000000-0000-0000-0000-000000000000"
                value={destinationId}
                onChange={(e) => setDestinationId(e.target.value)}
              />
            </Field>
            <div className="md:col-span-2">
              <Field
                label="Zugangsdaten"
                htmlFor="w-cred"
                errors={fieldErrors(err, 'credentialId')}
              >
                <div className="flex gap-2">
                  <Select
                    id="w-cred"
                    value={selected}
                    onChange={(e) => setCredentialId(e.target.value)}
                  >
                    <option value="">Bitte wählen …</option>
                    {credentials.data?.map((c) => (
                      <option key={c.id} value={c.id}>
                        {c.name} ({environmentLabels[c.environment]})
                      </option>
                    ))}
                  </Select>
                  <Button type="button" variant="outline" onClick={() => setAddingCredential(true)}>
                    <Plus />
                    Neu
                  </Button>
                </div>
              </Field>
            </div>
            {err && !(err instanceof ApiError && err.errors) && (
              <div className="md:col-span-2">
                <ErrorDisplay error={err} />
              </div>
            )}
            <div className="flex justify-between md:col-span-2">
              <Button type="button" variant="outline" onClick={onBack}>
                Zurück
              </Button>
              <Button
                type="submit"
                disabled={create.isPending || !idValid || !selected || name.trim() === ''}
              >
                {create.isPending ? 'Lege an …' : 'Zustellpunkt anlegen'}
              </Button>
            </div>
          </CardContent>
        </Card>
      </form>
      {/* Außerhalb des Formulars: Der Dialog hat ein eigenes. */}
      {addingCredential && (
        <CredentialDialog credential={null} onClose={() => setAddingCredential(false)} />
      )}
    </>
  );
}
