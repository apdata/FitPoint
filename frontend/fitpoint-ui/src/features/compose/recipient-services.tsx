import { StatusBadge } from '@/components/common/status-badge';
import type { DestinationInfo, PublicServiceInfo, SubmissionSchema } from '@/types/api';

interface RecipientServicesProps {
  destination: DestinationInfo;
  onSelect: (service: PublicServiceInfo, schema: SubmissionSchema | undefined) => void;
}

/** Leistungen und Fachdatenschemata des Empfängers zur Übernahme ins Formular. */
export function RecipientServices({ destination, onSelect }: RecipientServicesProps) {
  return (
    <div className="flex flex-col gap-2 rounded-md border p-3 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-medium">{destination.name ?? destination.destinationId}</span>
        <StatusBadge tone={destination.status === 'Active' ? 'success' : 'warning'}>
          {destination.status}
        </StatusBadge>
        <span className="text-muted-foreground">Typ {destination.type}</span>
      </div>
      {destination.services.length === 0 && (
        <p className="text-muted-foreground">Der Empfänger nennt keine Verwaltungsleistungen.</p>
      )}
      {destination.services.flatMap((service) => {
        const schemas =
          service.submissionSchemas.length > 0 ? service.submissionSchemas : [undefined];
        return schemas.map((schema) => (
          <button
            key={`${service.identifier}|${schema?.uri ?? ''}`}
            type="button"
            className="rounded-md border px-3 py-2 text-left hover:bg-muted"
            onClick={() => onSelect(service, schema)}
          >
            <div className="font-mono text-xs">{service.identifier}</div>
            {schema && (
              <div className="break-all font-mono text-xs text-muted-foreground">
                {schema.uri} {schema.format && `(${schema.format})`}
              </div>
            )}
            <div className="text-xs text-muted-foreground">
              Regionen: {service.regions.join(', ') || '–'} · Antwortkanäle:{' '}
              {service.replyChannels.join(', ') || '–'}
            </div>
          </button>
        ));
      })}
    </div>
  );
}
