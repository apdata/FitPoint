import { Field } from '@/components/common/field';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import { FIT_CONNECT_CHANNEL, externalChannelNames } from '@/lib/reply-channels';
import { fieldErrors } from '@/services/api-client';
import type { ExternalReplyChannel, ExternalReplyChannelType } from '@/types/api';

export type ReplyChoice = 'none' | 'FitConnect' | ExternalReplyChannelType;

const addressLabels: Record<ExternalReplyChannelType, string> = {
  Email: 'E-Mail-Adresse für Antworten',
  DeMail: 'De-Mail-Adresse für Antworten',
  Elster: 'ELSTER-Konto-ID',
  Fink: 'FINK-Postfachreferenz',
  IdBundDeMailbox: 'Kennung des Postfachs (UUID)',
};

interface ReplyChannelSectionProps {
  choice: ReplyChoice;
  /** FIT-Connect nur für Onlinedienste (Typ C). */
  allowFitConnect: boolean;
  /** Kanäle, die der Empfänger für die Leistung anbietet; undefined, solange unbekannt. */
  offered: string[] | undefined;
  schemaUri: string | null;
  external: ExternalReplyChannel | null;
  /** Fehler der letzten Anfrage. */
  error: unknown;
  onChoice: (choice: ReplyChoice) => void;
  onSchemaUriChange: (uri: string) => void;
  onExternalChange: (channel: ExternalReplyChannel) => void;
}

/** Wie der Empfänger antworten kann: über FIT-Connect oder über eine Adresse außerhalb. */
export function ReplyChannelSection({
  choice,
  allowFitConnect,
  offered,
  schemaUri,
  external,
  error,
  onChoice,
  onSchemaUriChange,
  onExternalChange,
}: ReplyChannelSectionProps) {
  const isMissing = (name: string) => offered !== undefined && !offered.includes(name);
  const option = (value: ReplyChoice, name: string) => (
    <option key={value} value={value} disabled={isMissing(name)}>
      {name}
      {value === 'Fink' && ' (veraltet)'}
      {isMissing(name) && ' (bietet der Empfänger nicht an)'}
    </option>
  );
  const chosenName =
    choice === 'none'
      ? null
      : choice === 'FitConnect'
        ? FIT_CONNECT_CHANNEL
        : externalChannelNames[choice];
  const blocked = chosenName !== null && isMissing(chosenName);
  const errors = (name: string) => fieldErrors(error, `externalReplyChannel.${name}`);

  return (
    <div className="grid gap-4 rounded-md border p-3 md:col-span-2 md:grid-cols-2">
      <div className="flex flex-col gap-2">
        <Field
          label="Antwortkanal"
          htmlFor="c-reply"
          errors={fieldErrors(error, 'externalReplyChannel')}
        >
          <Select
            id="c-reply"
            value={choice}
            onChange={(e) => onChoice(e.target.value as ReplyChoice)} // Optionen siehe unten
          >
            <option value="none">Keine Antworten</option>
            {allowFitConnect && option('FitConnect', FIT_CONNECT_CHANNEL)}
            {(Object.keys(externalChannelNames) as ExternalReplyChannelType[]).map((type) =>
              option(type, externalChannelNames[type]),
            )}
          </Select>
        </Field>
        {blocked ? (
          <p className="text-sm text-destructive">
            Der Empfänger bietet {chosenName} für diese Leistung nicht an. Ohne andere Auswahl geht
            die Einreichung ohne Antwortkanal raus.
          </p>
        ) : (
          external && (
            <p className="text-xs text-muted-foreground">
              Der Empfänger erhält nur die Adresse. Die Antwort läuft außerhalb von FIT-Connect und
              erscheint nicht in FitPoint.
            </p>
          )
        )}
      </div>

      {choice === 'FitConnect' && !blocked && (
        <Field
          label="Schema für Antworten (URI)"
          htmlFor="c-reply-schema"
          errors={fieldErrors(error, 'replySchemaUri')}
        >
          <Input
            id="c-reply-schema"
            className="font-mono"
            value={schemaUri ?? ''}
            onChange={(e) => onSchemaUriChange(e.target.value)}
          />
          <p className="text-xs text-muted-foreground">
            FitPoint erzeugt dafür ein eigenes Schlüsselpaar und holt Antworten beim Abruf ab.
          </p>
        </Field>
      )}

      {external && !blocked && (
        <>
          <Field
            label={addressLabels[external.type]}
            htmlFor="c-reply-address"
            errors={errors('address')}
          >
            <Input
              id="c-reply-address"
              value={external.address}
              onChange={(e) => onExternalChange({ ...external, address: e.target.value })}
            />
          </Field>
          {external.type === 'Email' && (
            <div className="md:col-span-2">
              <Field
                label="Öffentlicher PGP-Schlüssel (optional)"
                htmlFor="c-reply-pgp"
                errors={errors('pgpPublicKey')}
              >
                <Textarea
                  id="c-reply-pgp"
                  rows={3}
                  spellCheck={false}
                  className="font-mono text-xs"
                  placeholder="-----BEGIN PGP PUBLIC KEY BLOCK-----"
                  value={external.pgpPublicKey ?? ''}
                  onChange={(e) =>
                    onExternalChange({ ...external, pgpPublicKey: e.target.value || null })
                  }
                />
              </Field>
            </div>
          )}
          {external.type === 'Elster' && (
            <>
              <Field
                label="Lieferticket (optional)"
                htmlFor="c-reply-ticket"
                errors={errors('deliveryTicket')}
              >
                <Input
                  id="c-reply-ticket"
                  value={external.deliveryTicket ?? ''}
                  onChange={(e) =>
                    onExternalChange({ ...external, deliveryTicket: e.target.value || null })
                  }
                />
              </Field>
              <Field
                label="Geschäftszeichen (optional)"
                htmlFor="c-reply-reference"
                errors={errors('reference')}
              >
                <Input
                  id="c-reply-reference"
                  value={external.reference ?? ''}
                  onChange={(e) =>
                    onExternalChange({ ...external, reference: e.target.value || null })
                  }
                />
              </Field>
            </>
          )}
          {external.type === 'Fink' && (
            <Field
              label="Adresse des Servicekontos (optional)"
              htmlFor="c-reply-host"
              errors={errors('host')}
            >
              <Input
                id="c-reply-host"
                placeholder="https://…"
                value={external.host ?? ''}
                onChange={(e) => onExternalChange({ ...external, host: e.target.value || null })}
              />
            </Field>
          )}
          {external.type === 'IdBundDeMailbox' && (
            <label className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                checked={external.useStatusMonitor}
                onChange={(e) =>
                  onExternalChange({ ...external, useStatusMonitor: e.target.checked })
                }
              />
              Statusmonitor der DeutschlandID nutzen
            </label>
          )}
        </>
      )}
    </div>
  );
}
