import { useState } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ConnectionBadge } from '@/components/common/connection-badge';
import { ErrorDisplay } from '@/components/common/error-display';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { useDeliveryPoints } from '@/hooks/use-delivery-points';
import { useSetFitConnectMode, useSystemInfo } from '@/hooks/use-system-info';
import type { FitConnectMode } from '@/types/api';

const confirmTexts: Record<FitConnectMode, { title: string; description: string }> = {
  Production: {
    title: 'Echte Verbindung einschalten?',
    description:
      'Versand, Abruf, Annahme und Ablehnung gehen ab sofort an FIT-Connect, auch der automatische Abruf. Nachrichten aus dem Mock-Modus sind dort unbekannt. Verwenden Sie für die Simulation am besten eine eigene Datenbank.',
  },
  Mock: {
    title: 'Zum Mock-Modus wechseln?',
    description:
      'FitPoint simuliert die Kommunikation dann nur noch. Gesendete Nachrichten kommen bei niemandem an, neue Einreichungen werden nicht abgeholt. Der Abruf legt Testeinreichungen in der geöffneten Datenbank an.',
  },
};

/** Schalter zwischen Simulation und echter FIT-Connect-API. */
export function ModeSection() {
  const { data: info, error } = useSystemInfo();
  const { data: deliveryPoints } = useDeliveryPoints('', false);
  const setMode = useSetFitConnectMode();
  const [requested, setRequested] = useState<FitConnectMode | null>(null);
  const failure = error ?? setMode.error;
  const isReal = info?.fitConnectMode === 'Production';

  return (
    <Card>
      <CardHeader>
        <CardTitle>Verbindung zu FIT-Connect</CardTitle>
        <CardDescription>
          Ohne echte Verbindung simuliert FitPoint die Kommunikation (Mock-Modus). Die Umgebung
          TEST, STAGE oder PROD legen die Zugangsdaten des Zustellpunkts fest. Die Änderung wirkt
          sofort und bleibt nach einem Neustart erhalten.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <div className="flex items-center justify-between">
          <Label htmlFor="real-connection">Echte Verbindung zu FIT-Connect</Label>
          <Switch
            id="real-connection"
            checked={isReal}
            disabled={!info || setMode.isPending}
            onCheckedChange={(on) => setRequested(on ? 'Production' : 'Mock')}
          />
        </div>
        {isReal && deliveryPoints?.length === 0 && (
          <p className="text-sm text-muted-foreground">Noch kein aktiver Zustellpunkt.</p>
        )}
        {isReal && deliveryPoints && deliveryPoints.length > 0 && (
          <ul className="divide-y rounded-md border text-sm">
            {deliveryPoints.map((d) => (
              <li key={d.id} className="flex items-center justify-between gap-3 px-3 py-2">
                <span className="truncate">{d.name}</span>
                <ConnectionBadge environment={d.environment} />
              </li>
            ))}
          </ul>
        )}
        {failure && <ErrorDisplay error={failure} />}
        {requested && (
          <ConfirmDialog
            open
            onOpenChange={(open) => !open && setRequested(null)}
            title={confirmTexts[requested].title}
            description={confirmTexts[requested].description}
            confirmLabel="Umschalten"
            onConfirm={() => setMode.mutate(requested)}
          />
        )}
      </CardContent>
    </Card>
  );
}
