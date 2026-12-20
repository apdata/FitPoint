import { Loader2 } from 'lucide-react';

interface LoadingOverlayProps {
  label?: string;
}

export function LoadingOverlay({ label = 'Wird geladen …' }: LoadingOverlayProps) {
  return (
    <div className="flex items-center justify-center gap-2 p-10 text-muted-foreground" role="status">
      <Loader2 className="size-5 animate-spin" />
      <span>{label}</span>
    </div>
  );
}
