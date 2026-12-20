import { RefreshCw } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useAssignKeySet } from '@/hooks/use-key-sets';
import type { DeliveryPointDetails, KeySet } from '@/types/api';

interface AssignStepProps {
  keySet: KeySet;
  deliveryPoint: DeliveryPointDetails;
  onBack: () => void;
  onAssigned: (deliveryPoint: DeliveryPointDetails) => void;
}

/** Schlüsselwechsel: FitPoint übernimmt die neuen Schlüssel, bevor das Portal umgestellt wird. */
export function AssignStep({ keySet, deliveryPoint, onBack, onAssigned }: AssignStepProps) {
  const assign = useAssignKeySet(keySet.id);

  return (
    <Card>
      <CardHeader>
        <CardTitle>Neue Schlüssel in FitPoint übernehmen</CardTitle>
        <CardDescription>
          Der Zustellpunkt „{deliveryPoint.name}“ bekommt die Schlüssel „{keySet.name}“.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4 text-sm">
        <ul className="list-disc space-y-1 pl-5">
          <li>
            Der bisherige Entschlüsselungsschlüssel bleibt erhalten. Einreichungen, die noch damit
            verschlüsselt sind, bleiben lesbar.
          </li>
          <li>
            Der Signaturschlüssel wird ersetzt. Der neue muss deshalb schon im Portal eingetragen
            sein.
          </li>
        </ul>
        {assign.error && <ErrorDisplay error={assign.error} />}
        <div className="flex justify-between">
          <Button variant="outline" onClick={onBack}>
            Zurück
          </Button>
          <Button
            disabled={assign.isPending}
            onClick={() => assign.mutate(deliveryPoint.id, { onSuccess: onAssigned })}
          >
            <RefreshCw />
            {assign.isPending ? 'Übernehme …' : 'Schlüssel übernehmen'}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
