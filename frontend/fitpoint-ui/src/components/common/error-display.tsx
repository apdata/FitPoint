import { TriangleAlert } from 'lucide-react';
import { ApiError } from '@/services/api-client';

interface ErrorDisplayProps {
  error: unknown;
}

export function ErrorDisplay({ error }: ErrorDisplayProps) {
  const title = error instanceof Error ? error.message : 'Unbekannter Fehler';
  const detail = error instanceof ApiError ? error.detail : undefined;
  return (
    <div
      role="alert"
      className="flex items-start gap-3 rounded-lg border border-destructive/40 bg-destructive/10 p-4"
    >
      <TriangleAlert className="mt-0.5 size-5 shrink-0 text-destructive" />
      <div>
        <p className="font-medium text-destructive">{title}</p>
        {detail && <p className="mt-1 text-sm text-muted-foreground">{detail}</p>}
      </div>
    </div>
  );
}
