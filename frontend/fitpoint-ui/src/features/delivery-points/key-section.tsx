import { KeyRound, Plus, RefreshCw, Trash2 } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { Link } from 'react-router';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { Field } from '@/components/common/field';
import { StatusBadge } from '@/components/common/status-badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Textarea } from '@/components/ui/textarea';
import { ErrorDisplay } from '@/components/common/error-display';
import { useAddDeliveryPointKey, useRemoveDeliveryPointKey } from '@/hooks/use-delivery-points';
import { formatDate, formatDateTime } from '@/lib/format';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { DeliveryPointDetails, KeyInfo, KeyPurpose } from '@/types/api';

const purposeLabels: Record<KeyPurpose, string> = {
  Decryption: 'Entschlüsselungsschlüssel',
  Signature: 'Signaturschlüssel',
};

function isExpired(key: KeyInfo): boolean {
  return key.certificateValidUntil !== null && new Date(key.certificateValidUntil) <= new Date();
}

/** Schlüssel eines Zustellpunkts: ein Signaturschlüssel und beliebig viele zum Entschlüsseln. */
export function KeySection({ deliveryPoint }: { deliveryPoint: DeliveryPointDetails }) {
  const [adding, setAdding] = useState<KeyPurpose | null>(null);
  const [removing, setRemoving] = useState<KeyInfo | null>(null);
  const remove = useRemoveDeliveryPointKey(deliveryPoint.id);
  const keys = [
    ...deliveryPoint.decryptionKeys.map((k) => ({
      key: k,
      purpose: 'Decryption' as const,
    })),
    ...(deliveryPoint.signatureKey
      ? [{ key: deliveryPoint.signatureKey, purpose: 'Signature' as const }]
      : []),
  ];

  return (
    <Card>
      <CardHeader>
        <CardTitle>Sicherheit</CardTitle>
        <CardDescription>
          Private Schlüssel (JWK) zum Entschlüsseln eingehender Einreichungen und zum Signieren von
          Annahme und Ablehnung. Sie werden verschlüsselt gespeichert und nie wieder angezeigt.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {keys.length === 0 && (
          <p className="text-sm text-muted-foreground">Keine Schlüssel hinterlegt.</p>
        )}
        {keys.map(({ key, purpose }) => (
          <div key={key.id} className="flex items-center gap-3 rounded-md border px-3 py-2 text-sm">
            <KeyRound className="size-4 text-muted-foreground" />
            <span className="font-mono text-xs">{key.keyId}</span>
            <StatusBadge tone={purpose === 'Signature' ? 'primary' : 'neutral'}>
              {purposeLabels[purpose]}
            </StatusBadge>
            {purpose === 'Decryption' && key.isPrimary && (
              <StatusBadge tone="success">Primär</StatusBadge>
            )}
            <div className="ml-auto text-right text-xs text-muted-foreground">
              <p>Hinterlegt {formatDateTime(key.createdAt)}</p>
              <p className={isExpired(key) ? 'text-destructive' : undefined}>
                {key.certificateValidUntil
                  ? `Zertifikat gültig bis ${formatDate(key.certificateValidUntil)}`
                  : 'Zertifikatsablauf unbekannt, bitte Verbindung testen'}
              </p>
            </div>
            <Button
              variant="ghost"
              size="icon"
              aria-label="Schlüssel entfernen"
              onClick={() => setRemoving(key)}
            >
              <Trash2 />
            </Button>
          </div>
        ))}
        {remove.error && <ErrorDisplay error={remove.error} />}
        <div className="flex flex-wrap gap-2">
          {keys.length > 0 && (
            <Link
              to={`/delivery-points/wizard?fuer=${deliveryPoint.id}`}
              className={buttonVariants({ variant: 'outline', size: 'sm' })}
            >
              <RefreshCw />
              Schlüssel erneuern
            </Link>
          )}
          <Button variant="outline" size="sm" onClick={() => setAdding('Decryption')}>
            <Plus />
            Entschlüsselungsschlüssel
          </Button>
          <Button variant="outline" size="sm" onClick={() => setAdding('Signature')}>
            <Plus />
            {deliveryPoint.signatureKey ? 'Signaturschlüssel ersetzen' : 'Signaturschlüssel'}
          </Button>
        </div>
      </CardContent>
      {adding && (
        <AddKeyDialog
          deliveryPointId={deliveryPoint.id}
          purpose={adding}
          onClose={() => setAdding(null)}
        />
      )}
      <ConfirmDialog
        open={removing !== null}
        onOpenChange={(open) => !open && setRemoving(null)}
        title="Schlüssel entfernen?"
        description={`Der Schlüssel „${removing?.keyId ?? ''}“ wird gelöscht. Einreichungen, die damit verschlüsselt wurden, lassen sich danach nicht mehr entschlüsseln.`}
        confirmLabel="Entfernen"
        onConfirm={() => removing && remove.mutate(removing.id)}
      />
    </Card>
  );
}

interface AddKeyDialogProps {
  deliveryPointId: string;
  purpose: KeyPurpose;
  onClose: () => void;
}

function AddKeyDialog({ deliveryPointId, purpose, onClose }: AddKeyDialogProps) {
  const [jwk, setJwk] = useState('');
  const add = useAddDeliveryPointKey(deliveryPointId);

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    add.mutate({ purpose, jwk }, { onSuccess: onClose });
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogTitle>{purposeLabels[purpose]} hinterlegen</DialogTitle>
        <DialogDescription>
          Privaten RSA-Schlüssel als JWK (JSON) einfügen. Er muss die Felder „kid“ und „d“
          enthalten.
        </DialogDescription>
        <form onSubmit={onSubmit} className="flex flex-col gap-4">
          <Field label="JWK" htmlFor="jwk" errors={fieldErrors(add.error, 'jwk')}>
            <Textarea
              id="jwk"
              rows={10}
              spellCheck={false}
              autoComplete="off"
              value={jwk}
              onChange={(e) => setJwk(e.target.value)}
              autoFocus
            />
          </Field>
          {add.error instanceof ApiError && !add.error.errors && <ErrorDisplay error={add.error} />}
          <div className="flex justify-end gap-2">
            <Button type="button" variant="outline" onClick={onClose}>
              Abbrechen
            </Button>
            <Button type="submit" disabled={add.isPending || jwk.trim() === ''}>
              Hinterlegen
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
