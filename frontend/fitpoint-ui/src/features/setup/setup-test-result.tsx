import { CheckCircle2, XCircle } from 'lucide-react';
import type { SetupTestResult } from '@/types/api';

export function SetupTestResultView({ result }: { result: SetupTestResult }) {
  const ok = result.canConnect;
  const Icon = ok ? CheckCircle2 : XCircle;
  return (
    <div className="flex items-start gap-3 rounded-lg border bg-muted/50 p-4 text-sm">
      <Icon className={ok ? 'size-5 text-success' : 'size-5 text-destructive'} />
      <div className="flex flex-col gap-1">
        <p className="font-medium">{result.message}</p>
        <p className="text-muted-foreground">
          Datei vorhanden: {result.fileExists ? 'ja' : 'nein'} · FitPoint-Datenbank:{' '}
          {result.isFitPointDatabase ? 'ja' : 'nein'}
        </p>
        {result.pendingMigrations.length > 0 && (
          <p className="text-muted-foreground">
            Ausstehende Migrationen: {result.pendingMigrations.join(', ')}
          </p>
        )}
      </div>
    </div>
  );
}
