import { ArrowLeft, Check } from 'lucide-react';
import { useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { ErrorDisplay } from '@/components/common/error-display';
import { AssignStep } from '@/features/key-wizard/assign-step';
import { CreateKeysStep } from '@/features/key-wizard/create-keys-step';
import { DeliveryPointStep } from '@/features/key-wizard/delivery-point-step';
import { DoneStep } from '@/features/key-wizard/done-step';
import { PortalStep } from '@/features/key-wizard/portal-step';
import { useDeliveryPoint } from '@/hooks/use-delivery-points';
import { cn } from '@/lib/utils';
import type { DeliveryPointDetails, KeySet } from '@/types/api';

const steps = ['Schlüssel erzeugen', 'Im Portal eintragen', 'Zustellpunkt erfassen', 'Prüfen'];
const renewSteps = ['Schlüssel erzeugen', 'Im Portal eintragen', 'Übernehmen', 'Umstellen'];

/**
 * Assistent: von neuen Schlüsseln bis zum geprüften Verwaltungs-Zustellpunkt.
 * Mit `?fuer=<id>` erneuert er die Schlüssel eines bestehenden Zustellpunkts.
 */
export function KeyWizardPage() {
  const [step, setStep] = useState(0);
  const [keySet, setKeySet] = useState<KeySet | null>(null);
  const [deliveryPoint, setDeliveryPoint] = useState<DeliveryPointDetails | null>(null);
  const renewId = useSearchParams()[0].get('fuer') ?? undefined;
  const renew = useDeliveryPoint(renewId);
  const onDone = (saved: DeliveryPointDetails): void => {
    setDeliveryPoint(saved);
    setStep(3);
  };

  return (
    <div className="flex max-w-4xl flex-col gap-4">
      <Link
        to="/delivery-points"
        className="flex w-fit items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeft className="size-4" />
        Alle Zustellpunkte
      </Link>
      <h2 className="text-lg font-semibold">
        {renewId
          ? `Schlüssel erneuern${renew.data ? `: ${renew.data.name}` : ''}`
          : 'Zustellpunkt mit neuen Schlüsseln einrichten'}
      </h2>
      {renew.error && <ErrorDisplay error={renew.error} />}

      <ol className="flex flex-wrap gap-x-6 gap-y-2">
        {(renewId ? renewSteps : steps).map((label, i) => (
          <li
            key={label}
            aria-current={i === step ? 'step' : undefined}
            className={cn(
              'flex items-center gap-2 text-sm',
              i === step ? 'font-medium text-foreground' : 'text-muted-foreground',
            )}
          >
            <span
              className={cn(
                'flex size-6 items-center justify-center rounded-full border text-xs',
                i <= step && 'border-primary bg-primary text-primary-foreground',
              )}
            >
              {i < step ? <Check className="size-3.5" /> : i + 1}
            </span>
            {label}
          </li>
        ))}
      </ol>

      {step === 0 && (
        <CreateKeysStep
          onSelect={(selected) => {
            setKeySet(selected);
            setStep(1);
          }}
        />
      )}
      {step === 1 && keySet && (!renewId || renew.data) && (
        <PortalStep
          keySet={keySet}
          renew={renew.data}
          onCreated={onDone}
          onBack={() => setStep(0)}
          onNext={() => setStep(2)}
        />
      )}
      {step === 2 && keySet && !renewId && (
        <DeliveryPointStep keySet={keySet} onBack={() => setStep(1)} onCreated={onDone} />
      )}
      {step === 2 && keySet && renew.data && (
        <AssignStep
          keySet={keySet}
          deliveryPoint={renew.data}
          onBack={() => setStep(1)}
          onAssigned={onDone}
        />
      )}
      {step === 3 && deliveryPoint && (
        <DoneStep deliveryPoint={deliveryPoint} renewed={renewId !== undefined} />
      )}
    </div>
  );
}
