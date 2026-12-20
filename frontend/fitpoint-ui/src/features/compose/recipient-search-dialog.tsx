import { MapPin, Search } from 'lucide-react';
import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { useAreaSearch, useRecipientSearch } from '@/hooks/use-outbox';
import { cn } from '@/lib/utils';

interface RecipientSearchDialogProps {
  senderId: string;
  initialService: string;
  onClose: () => void;
  onSelect: (destinationId: string, serviceIdentifier: string) => void;
}

/** Zuständigen Zustellpunkt über Leistung und Ort finden. */
export function RecipientSearchDialog({
  senderId,
  initialService,
  onClose,
  onSelect,
}: RecipientSearchDialogProps) {
  const [service, setService] = useState(initialService);
  const [place, setPlace] = useState('');
  const [areaId, setAreaId] = useState<string | null>(null);
  const areas = useAreaSearch();
  const recipients = useRecipientSearch();
  const serviceIdentifier = service.trim();

  const findAreas = (e: SyntheticEvent): void => {
    e.preventDefault();
    // Das Ereignis liefe sonst im React-Baum weiter und schickte das Versandformular ab.
    e.stopPropagation();
    setAreaId(null);
    recipients.reset();
    areas.mutate({ senderId, search: place });
  };

  const findRecipients = (id: string): void => {
    setAreaId(id);
    recipients.mutate({ senderId, serviceIdentifier, areaId: id });
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogTitle>Zuständigen Empfänger suchen</DialogTitle>
        <DialogDescription>
          FitPoint fragt das Verzeichnis von FIT-Connect nach Leistung und Ort.
        </DialogDescription>
        <form onSubmit={findAreas} className="mt-4 flex flex-col gap-4">
          <Field label="Leistung (URN oder Leistungsschlüssel)" htmlFor="rs-service">
            <Input
              id="rs-service"
              className="font-mono"
              placeholder="urn:de:fim:leika:leistung:…"
              value={service}
              onChange={(e) => {
                setService(e.target.value);
                setAreaId(null);
                recipients.reset();
              }}
            />
          </Field>
          <Field label="Ort oder Postleitzahl" htmlFor="rs-place">
            <div className="flex gap-2">
              <Input
                id="rs-place"
                value={place}
                onChange={(e) => setPlace(e.target.value)}
                autoFocus
              />
              <Button
                type="submit"
                variant="outline"
                disabled={areas.isPending || serviceIdentifier === '' || place.trim().length < 2}
              >
                <Search />
                {areas.isPending ? 'Suche …' : 'Ort suchen'}
              </Button>
            </div>
          </Field>
        </form>

        <div className="mt-4 flex flex-col gap-4 text-sm">
          {areas.error && <ErrorDisplay error={areas.error} />}
          {areas.data?.length === 0 && (
            <p className="text-muted-foreground">Kein Ort gefunden. Schreibweise prüfen.</p>
          )}
          {areas.data && areas.data.length > 0 && (
            <section className="flex flex-col gap-2">
              <h3 className="font-medium">Ort wählen</h3>
              <div className="flex max-h-40 flex-wrap gap-2 overflow-y-auto">
                {areas.data.map((a) => (
                  <button
                    key={a.id}
                    type="button"
                    aria-pressed={a.id === areaId}
                    className={cn(
                      'flex items-center gap-1 rounded-md border px-2.5 py-1 hover:bg-muted',
                      a.id === areaId && 'border-primary bg-primary/10',
                    )}
                    onClick={() => findRecipients(a.id)}
                  >
                    <MapPin className="size-3.5 text-muted-foreground" />
                    {a.name}
                    {a.type && <span className="text-xs text-muted-foreground">({a.type})</span>}
                  </button>
                ))}
              </div>
            </section>
          )}

          {recipients.isPending && (
            <p className="text-muted-foreground">Suche zuständige Stellen …</p>
          )}
          {recipients.error && <ErrorDisplay error={recipients.error} />}
          {recipients.data && (
            <section className="flex flex-col gap-2">
              <h3 className="font-medium">Zuständige Zustellpunkte</h3>
              {recipients.data.recipients.length === 0 && (
                <p className="text-muted-foreground">
                  Für diese Leistung ist an diesem Ort kein Zustellpunkt eingetragen.
                </p>
              )}
              {recipients.data.recipients.map((r) => (
                <button
                  key={r.destinationId}
                  type="button"
                  className="rounded-md border px-3 py-2 text-left hover:bg-muted"
                  onClick={() => onSelect(r.destinationId, serviceIdentifier)}
                >
                  <div className="font-medium">{r.name}</div>
                  {r.address && <div className="text-xs text-muted-foreground">{r.address}</div>}
                  <div className="font-mono text-xs text-muted-foreground">{r.destinationId}</div>
                </button>
              ))}
              {recipients.data.discarded > 0 && (
                <p className="text-xs text-warning">
                  {recipients.data.discarded} Treffer ausgeblendet, weil ihre Signatur ungültig ist.
                </p>
              )}
            </section>
          )}
        </div>
      </DialogContent>
    </Dialog>
  );
}
