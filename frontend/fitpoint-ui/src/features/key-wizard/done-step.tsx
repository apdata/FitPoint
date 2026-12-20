import { CheckCircle2, TriangleAlert } from 'lucide-react';
import { useEffect } from 'react';
import { Link } from 'react-router';
import { ErrorDisplay } from '@/components/common/error-display';
import { useUpdatePortalDestination } from '@/hooks/use-portal';
import { Button, buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { DestinationInfoView } from '@/features/delivery-points/destination-info-view';
import { useTestConnection } from '@/hooks/use-delivery-points';
import type { DeliveryPointDetails } from '@/types/api';

interface DoneStepProps {
  deliveryPoint: DeliveryPointDetails;
  /** Schlüsselwechsel an einem bestehenden Zustellpunkt. */
  renewed: boolean;
}

/** Testet die Verbindung sofort, damit ein falsch eingetragener Schlüssel gleich auffällt. */
export function DoneStep({ deliveryPoint, renewed }: DoneStepProps) {
  const { mutate, data, error, isPending } = useTestConnection(deliveryPoint.id);
  const activate = useUpdatePortalDestination(deliveryPoint.credentialId);
  const newKeyId = deliveryPoint.decryptionKeys.find((k) => k.isPrimary)?.keyId;
  useEffect(() => mutate(), [mutate]);
  const ok = data?.success && data.message === 'Verbindung erfolgreich.';

  return (
    <Card>
      <CardHeader>
        <CardTitle>
          {renewed
            ? 'Jetzt den neuen Verschlüsselungsschlüssel im Portal aktivieren'
            : `Zustellpunkt „${deliveryPoint.name}“ ist angelegt`}
        </CardTitle>
        <CardDescription>
          {renewed &&
            'Wählen Sie ihn beim Zustellpunkt als aktiven Schlüssel und testen Sie erneut. '}
          Beide Schlüssel sind hinterlegt. Der Verbindungstest vergleicht sie mit dem, was im Portal
          eingetragen ist.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        {isPending && <p className="text-sm text-muted-foreground">Teste die Verbindung …</p>}
        {error && <ErrorDisplay error={error} />}
        {data && (
          <p className="flex items-start gap-2 text-sm">
            {ok ? (
              <CheckCircle2 className="mt-0.5 size-4 shrink-0 text-success" />
            ) : (
              <TriangleAlert className="mt-0.5 size-4 shrink-0 text-warning" />
            )}
            {data.message}
          </p>
        )}
        {data?.destination && <DestinationInfoView destination={data.destination} />}
        {activate.error && <ErrorDisplay error={activate.error} />}
        <div className="flex flex-wrap justify-end gap-2">
          {renewed && newKeyId && data?.destination?.encryptionKeyId !== newKeyId && (
            <Button
              disabled={activate.isPending || activate.isSuccess}
              onClick={() =>
                activate.mutate(
                  {
                    destinationId: deliveryPoint.destinationId,
                    body: { encryptionKeyId: newKeyId },
                  },
                  { onSuccess: () => mutate() },
                )
              }
            >
              {activate.isPending
                ? 'Aktiviere …'
                : activate.isSuccess
                  ? 'Schlüssel aktiviert'
                  : 'Ohne Portal aktivieren (Verwaltungsrecht nötig)'}
            </Button>
          )}
          <Button variant="outline" disabled={isPending} onClick={() => mutate()}>
            Erneut testen
          </Button>
          <Link to={`/delivery-points/${deliveryPoint.id}`} className={buttonVariants()}>
            Zum Zustellpunkt
          </Link>
        </div>
      </CardContent>
    </Card>
  );
}
