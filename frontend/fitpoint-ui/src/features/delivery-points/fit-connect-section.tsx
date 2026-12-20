import { CheckCircle2, Download, PlugZap, XCircle } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { DestinationInfoView } from '@/features/delivery-points/destination-info-view';
import { describeSync } from '@/features/delivery-points/sync-summary';
import { useSyncDeliveryPoint, useTestConnection } from '@/hooks/use-delivery-points';
import { formatDateTime } from '@/lib/format';
import type { DeliveryPointDetails } from '@/types/api';

/** Verbindungstest, Abruf und die bei FIT-Connect hinterlegte Konfiguration eines Zustellpunkts. */
export function FitConnectSection({ deliveryPoint }: { deliveryPoint: DeliveryPointDetails }) {
  const test = useTestConnection(deliveryPoint.id);
  const sync = useSyncDeliveryPoint(deliveryPoint.id);

  return (
    <Card>
      <CardHeader>
        <CardTitle>FIT-Connect</CardTitle>
        <CardDescription>
          Der Verbindungstest meldet sich mit den Zugangsdaten an und liest die Konfiguration, die
          im Self-Service-Portal für diesen Zustellpunkt hinterlegt ist.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" disabled={test.isPending} onClick={() => test.mutate()}>
            <PlugZap />
            {test.isPending ? 'Teste …' : 'Verbindung testen'}
          </Button>
          <Button variant="outline" disabled={sync.isPending} onClick={() => sync.mutate()}>
            <Download />
            {sync.isPending
              ? 'Rufe ab …'
              : deliveryPoint.type === 'Administration'
                ? 'Einreichungen abrufen'
                : 'Antworten abrufen'}
          </Button>
        </div>

        {test.error && <ErrorDisplay error={test.error} />}
        {sync.error && <ErrorDisplay error={sync.error} />}

        {sync.data && (
          <ResultLine
            success={sync.data.success}
            text={
              sync.data.success
                ? `Abruf abgeschlossen: ${describeSync(sync.data)}.`
                : (sync.data.error ?? 'Abruf fehlgeschlagen.')
            }
          />
        )}

        {test.data && (
          <>
            <ResultLine success={test.data.success} text={test.data.message} />
            <p className="text-xs text-muted-foreground">
              Getestet: {formatDateTime(test.data.testedAt)}
            </p>
            {test.data.destination && <DestinationInfoView destination={test.data.destination} />}
          </>
        )}
      </CardContent>
    </Card>
  );
}

function ResultLine({ success, text }: { success: boolean; text: string }) {
  return (
    <div className="flex items-start gap-2 text-sm">
      {success ? (
        <CheckCircle2 className="mt-0.5 size-4 shrink-0 text-green-600" />
      ) : (
        <XCircle className="mt-0.5 size-4 shrink-0 text-destructive" />
      )}
      <span>{text}</span>
      {!success && <StatusBadge tone="danger">Fehler</StatusBadge>}
    </div>
  );
}
