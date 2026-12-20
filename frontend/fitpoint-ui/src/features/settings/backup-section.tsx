import { DatabaseBackup } from 'lucide-react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { useBackups, useCreateBackup } from '@/hooks/use-backups';
import { formatSize } from '@/lib/files';
import { formatDateTime } from '@/lib/format';

const SHOWN = 5;

export function BackupSection() {
  const { data, error } = useBackups();
  const create = useCreateBackup();
  const failure = error ?? create.error;

  return (
    <Card>
      <CardHeader>
        <CardTitle>Datensicherung</CardTitle>
        <CardDescription>
          Eine Sicherung enthält die ganze Datenbank mit Nachrichten und Anhängen. Zum
          Wiederherstellen kopieren Sie die Datei an einen anderen Ort und öffnen sie über
          „Datenbank wechseln“. Gespeicherte Secrets und Schlüssel lassen sich nur mit demselben
          Windows-Konto auf diesem Rechner lesen.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {data && (
          <div>
            <p className="text-sm text-muted-foreground">Ordner</p>
            <p className="break-all font-mono text-sm">{data.directory}</p>
          </div>
        )}
        {data?.backups.length === 0 && (
          <p className="text-sm text-muted-foreground">Noch keine Sicherung vorhanden.</p>
        )}
        {data && data.backups.length > 0 && (
          <ul className="divide-y rounded-md border text-sm">
            {data.backups.slice(0, SHOWN).map((b) => (
              <li key={b.fileName} className="flex flex-wrap items-center gap-x-3 px-3 py-2">
                <span className="font-medium">{formatDateTime(b.createdAt)}</span>
                <span className="text-xs text-muted-foreground">
                  {b.isAutomatic ? 'automatisch' : 'von Hand'} · {formatSize(b.size)}
                </span>
                <span className="ml-auto break-all font-mono text-xs text-muted-foreground">
                  {b.fileName}
                </span>
              </li>
            ))}
          </ul>
        )}
        {failure && <ErrorDisplay error={failure} />}
        <div>
          <Button variant="outline" disabled={create.isPending} onClick={() => create.mutate()}>
            <DatabaseBackup />
            {create.isPending ? 'Sichere …' : 'Jetzt sichern'}
          </Button>
        </div>
      </CardContent>
    </Card>
  );
}
