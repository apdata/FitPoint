import type { ReactNode } from 'react';
import { DestinationStatusBadge } from '@/features/delivery-points/destination-status-badge';
import type { DestinationInfo } from '@/types/api';

/** Zeigt die Destination-Konfiguration in den Abschnitten des Self-Service-Portals. */
export function DestinationInfoView({ destination }: { destination: DestinationInfo }) {
  const contact = destination.contact;
  const contactText = contact
    ? [contact.legalName, contact.unit, contact.address, contact.phone, contact.email]
        .filter((v): v is string => Boolean(v))
        .join(' · ')
    : '';

  return (
    <div className="flex flex-col gap-4 rounded-md border p-4 text-sm">
      <div className="grid gap-3 md:grid-cols-3">
        <Info label="Status">
          <DestinationStatusBadge status={destination.status} />
        </Info>
        <Info label="Name bei FIT-Connect">{destination.name ?? '–'}</Info>
        <Info label="Typ">{destination.type}</Info>
        <Info label="Metadatenschemas">
          {destination.metadataVersions.length > 0 ? destination.metadataVersions.join(', ') : '–'}
        </Info>
        <Info label="Aktiver Verschlüsselungsschlüssel">
          <span className="font-mono text-xs">{destination.encryptionKeyId ?? '–'}</span>
        </Info>
        <Info label="Ansprechpartner">{contactText || '–'}</Info>
      </div>

      <div>
        <p className="mb-2 text-xs text-muted-foreground">Verwaltungsleistungen</p>
        {destination.services.length === 0 ? (
          <p className="text-muted-foreground">Keine Verwaltungsleistungen hinterlegt.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b text-xs uppercase text-muted-foreground">
                  <th className="px-2 py-1.5 font-medium">Leistung (URN)</th>
                  <th className="px-2 py-1.5 font-medium">Regionen</th>
                  <th className="px-2 py-1.5 font-medium">Fachdatenschemata</th>
                  <th className="px-2 py-1.5 font-medium">Antwortkanäle</th>
                </tr>
              </thead>
              <tbody>
                {destination.services.map((s) => (
                  <tr key={s.identifier} className="border-b align-top last:border-0">
                    <td className="px-2 py-1.5 font-mono text-xs">{s.identifier}</td>
                    <td className="px-2 py-1.5">{s.regions.join(', ') || '–'}</td>
                    <td className="px-2 py-1.5">
                      {s.submissionSchemas.map((schema) => (
                        <div key={schema.uri} className="break-all font-mono text-xs">
                          {schema.uri}
                          {schema.format && (
                            <span className="ml-1 text-muted-foreground">({schema.format})</span>
                          )}
                        </div>
                      ))}
                    </td>
                    <td className="px-2 py-1.5">{s.replyChannels.join(', ') || '–'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

function Info({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <p className="text-xs text-muted-foreground">{label}</p>
      <div className="font-medium">{children}</div>
    </div>
  );
}
