import { CheckCircle2, CloudUpload, Copy, Download } from 'lucide-react';
import { useState } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { CodeView } from '@/components/common/code-view';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { PortalCreateDialog } from '@/features/portal/portal-create-dialog';
import { useUploadPortalKeys } from '@/hooks/use-portal';
import { downloadBlob } from '@/lib/payload-format';
import type { DeliveryPointDetails, KeySet, PublicKey } from '@/types/api';

interface PortalStepProps {
  keySet: KeySet;
  /** Gesetzt beim Schlüsselwechsel an einem bestehenden Zustellpunkt. */
  renew: DeliveryPointDetails | undefined;
  /** Der Zustellpunkt wurde direkt bei FIT-Connect angelegt. */
  onCreated: (deliveryPoint: DeliveryPointDetails) => void;
  onBack: () => void;
  onNext: () => void;
}

export function PortalStep({ keySet, renew, onCreated, onBack, onNext }: PortalStepProps) {
  const upload = useUploadPortalKeys();
  const [creating, setCreating] = useState(false);

  return (
    <Card>
      <CardHeader>
        <CardTitle>Öffentliche Schlüssel im Self-Service-Portal eintragen</CardTitle>
        <CardDescription>
          {renew
            ? 'Fügen Sie beide öffentlichen Schlüssel beim bestehenden Zustellpunkt hinzu. Den neuen Verschlüsselungsschlüssel noch nicht aktivieren: Das folgt erst, wenn FitPoint ihn übernommen hat.'
            : 'Legen Sie den Zustellpunkt im Portal an und fügen Sie dort beide öffentlichen Schlüssel ein. Danach zeigt das Portal die Destination-ID für den nächsten Schritt.'}{' '}
          Sie können den Assistenten zwischendurch schließen und später fortsetzen.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-5">
        <div className="flex flex-col gap-2 rounded-md border p-3 text-sm">
          <p className="text-muted-foreground">
            Mit Verwaltungsrecht geht das auch ohne Portal: FitPoint überträgt nur die öffentlichen
            Schlüssel.
          </p>
          {renew ? (
            <Button
              variant="outline"
              className="w-fit"
              disabled={upload.isPending || upload.isSuccess}
              onClick={() =>
                upload.mutate({
                  credentialId: renew.credentialId,
                  destinationId: renew.destinationId,
                  keySetId: keySet.id,
                })
              }
            >
              <CloudUpload />
              {upload.isPending ? 'Lade hoch …' : 'Beide Schlüssel hochladen'}
            </Button>
          ) : (
            <Button variant="outline" className="w-fit" onClick={() => setCreating(true)}>
              <CloudUpload />
              Direkt bei FIT-Connect anlegen
            </Button>
          )}
          {upload.isSuccess && (
            <p className="flex items-center gap-2">
              <CheckCircle2 className="size-4 text-success" />
              Beide Schlüssel sind hochgeladen. Weiter mit dem nächsten Schritt.
            </p>
          )}
          {upload.error && <ErrorDisplay error={upload.error} />}
        </div>
        <PublicKeyBlock
          title="1. Verschlüsselung (wrapKey)"
          hint="Damit verschlüsseln Absender ihre Einreichungen."
          value={keySet.encryption}
          fileName="verschluesselung"
        />
        <PublicKeyBlock
          title="2. Signaturprüfung (verify)"
          hint="Damit prüfen Absender Ihre Annahmen und Ablehnungen."
          value={keySet.signature}
          fileName="signatur"
        />
        <div className="flex justify-between">
          <Button variant="outline" onClick={onBack}>
            Zurück
          </Button>
          <Button onClick={onNext}>Weiter</Button>
        </div>
      </CardContent>
      {creating && (
        <PortalCreateDialog
          keySet={keySet}
          onClose={() => setCreating(false)}
          onCreated={onCreated}
        />
      )}
    </Card>
  );
}

interface PublicKeyBlockProps {
  title: string;
  hint: string;
  value: PublicKey;
  fileName: string;
}

function PublicKeyBlock({ title, hint, value, fileName }: PublicKeyBlockProps) {
  const [copied, setCopied] = useState(false);

  const copy = async () => {
    await navigator.clipboard.writeText(value.jwk);
    setCopied(true);
    setTimeout(() => setCopied(false), 1500);
  };
  const save = (content: string, name: string, type: string) =>
    downloadBlob(new Blob([content], { type }), name);

  return (
    <section className="flex flex-col gap-2">
      <div className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h3 className="text-sm font-medium">{title}</h3>
          <p className="text-xs text-muted-foreground">{hint}</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button size="sm" onClick={() => void copy()}>
            <Copy />
            {copied ? 'Kopiert' : 'Kopieren'}
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() => save(value.jwk, `${fileName}.oeffentlich.jwk.json`, 'application/json')}
          >
            <Download />
            JWK
          </Button>
          <Button
            variant="outline"
            size="sm"
            onClick={() =>
              save(value.certificatePem, `${fileName}.zertifikat.pem`, 'application/x-pem-file')
            }
          >
            <Download />
            Zertifikat
          </Button>
        </div>
      </div>
      <CodeView text={value.jwk} format="Json" className="max-h-40" />
    </section>
  );
}
