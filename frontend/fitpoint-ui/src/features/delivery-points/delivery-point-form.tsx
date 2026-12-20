import { useState, type SyntheticEvent } from 'react';
import { Link } from 'react-router';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { deliveryPointTypeLabels, environmentLabels } from '@/features/delivery-points/labels';
import { useCredentials } from '@/hooks/use-credentials';
import { useSaveDeliveryPoint } from '@/hooks/use-delivery-points';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { DeliveryPointDetails, DeliveryPointType, SaveDeliveryPoint } from '@/types/api';

interface DeliveryPointFormProps {
  deliveryPoint: DeliveryPointDetails | null;
  onSaved: (saved: DeliveryPointDetails) => void;
}

/** Stammdaten eines Zustellpunkts, zum Anlegen (ohne `deliveryPoint`) und Bearbeiten. */
export function DeliveryPointForm({ deliveryPoint, onSaved }: DeliveryPointFormProps) {
  const { data: credentials } = useCredentials();
  const save = useSaveDeliveryPoint();
  const err = save.error;
  const [form, setForm] = useState<SaveDeliveryPoint>({
    name: deliveryPoint?.name ?? '',
    destinationId: deliveryPoint?.destinationId ?? '',
    type: deliveryPoint?.type ?? 'Administration',
    credentialId: deliveryPoint?.credentialId ?? '',
    isActive: deliveryPoint?.isActive ?? true,
  });

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    save.mutate(
      {
        id: deliveryPoint?.id ?? null,
        body: { ...form, destinationId: form.destinationId.trim() },
      },
      { onSuccess: onSaved },
    );
  };

  return (
    <form onSubmit={onSubmit}>
      <Card>
        <CardHeader>
          <CardTitle>Stammdaten</CardTitle>
        </CardHeader>
        <CardContent className="grid gap-5 md:grid-cols-2">
          <Field label="Name" htmlFor="dp-name" errors={fieldErrors(err, 'name')}>
            <Input
              id="dp-name"
              value={form.name}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
            />
          </Field>
          <Field
            label="Destination-ID"
            htmlFor="dp-dest"
            errors={fieldErrors(err, 'destinationId')}
          >
            <Input
              id="dp-dest"
              className="font-mono"
              placeholder="00000000-0000-0000-0000-000000000000"
              value={form.destinationId}
              onChange={(e) => setForm({ ...form, destinationId: e.target.value })}
            />
          </Field>
          <Field label="Typ" htmlFor="dp-type" errors={fieldErrors(err, 'type')}>
            <Select
              id="dp-type"
              value={form.type}
              onChange={(e) => setForm({ ...form, type: e.target.value as DeliveryPointType })} // Optionen begrenzt
            >
              {Object.entries(deliveryPointTypeLabels).map(([value, label]) => (
                <option key={value} value={value}>
                  {label}
                </option>
              ))}
            </Select>
          </Field>
          <Field label="Zugangsdaten" htmlFor="dp-cred" errors={fieldErrors(err, 'credentialId')}>
            <Select
              id="dp-cred"
              value={form.credentialId}
              onChange={(e) => setForm({ ...form, credentialId: e.target.value })}
            >
              <option value="">Bitte wählen …</option>
              {credentials?.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name} ({environmentLabels[c.environment]})
                </option>
              ))}
            </Select>
            {credentials?.length === 0 && (
              <p className="text-xs text-muted-foreground">
                Noch keine Zugangsdaten vorhanden.{' '}
                <Link to="/delivery-points/credentials" className="text-primary hover:underline">
                  Zugangsdaten anlegen
                </Link>
              </p>
            )}
          </Field>
          <div className="flex items-center gap-3">
            <Switch
              id="dp-active"
              checked={form.isActive}
              onCheckedChange={(isActive) => setForm({ ...form, isActive })}
            />
            <Label htmlFor="dp-active">
              Aktiv (wird synchronisiert und ist für den Versand wählbar)
            </Label>
          </div>
          {err instanceof ApiError && !err.errors && (
            <div className="md:col-span-2">
              <ErrorDisplay error={err} />
            </div>
          )}
          <div className="flex justify-end gap-2 md:col-span-2">
            <Button type="submit" disabled={save.isPending}>
              Speichern
            </Button>
          </div>
        </CardContent>
      </Card>
    </form>
  );
}
