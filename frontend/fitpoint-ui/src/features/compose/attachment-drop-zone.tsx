import { FileUp, Paperclip, X } from 'lucide-react';
import { useRef, useState, type DragEvent, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { effectiveLimit, formatSize } from '@/lib/files';
import { cn } from '@/lib/utils';
import type { ApplicableLimits } from '@/types/api';

interface FileDropAreaProps {
  onFiles: (files: File[]) => void;
  /** Hinweis beim Ziehen. */
  label?: string;
  className?: string;
  children: ReactNode;
}

/**
 * Fläche, auf der Dateien abgelegt werden können; zeigt beim Ziehen einen Hinweis darüber.
 * Liegt eine Fläche in einer anderen, erhält nur die innere die Dateien.
 */
export function FileDropArea({
  onFiles,
  label = 'Loslassen, um die Dateien anzuhängen',
  className,
  children,
}: FileDropAreaProps) {
  const [dragging, setDragging] = useState(false);
  const depth = useRef(0);

  const hasFiles = (e: DragEvent) => e.dataTransfer.types.includes('Files');

  return (
    <div
      className={cn('relative', className)}
      onDragEnter={(e) => {
        if (!hasFiles(e)) return;
        e.stopPropagation();
        depth.current += 1;
        setDragging(true);
      }}
      onDragOver={(e) => {
        if (!hasFiles(e)) return;
        e.preventDefault();
        e.stopPropagation();
        e.dataTransfer.dropEffect = 'copy';
      }}
      onDragLeave={(e) => {
        if (!hasFiles(e)) return;
        e.stopPropagation();
        depth.current = Math.max(0, depth.current - 1);
        if (depth.current === 0) setDragging(false);
      }}
      onDrop={(e) => {
        if (!hasFiles(e)) return;
        e.preventDefault();
        e.stopPropagation();
        depth.current = 0;
        setDragging(false);
        onFiles([...e.dataTransfer.files]);
      }}
    >
      {children}
      {dragging && (
        <div className="pointer-events-none absolute inset-0 z-20 flex items-center justify-center rounded-xl border-2 border-dashed border-primary bg-primary/10 backdrop-blur-[1px]">
          <p className="flex items-center gap-2 rounded-md bg-background px-4 py-2 text-sm font-medium shadow">
            <FileUp className="size-4 text-primary" />
            {label}
          </p>
        </div>
      )}
    </div>
  );
}

interface AttachmentListProps {
  files: File[];
  /** Grenzen bei FIT-Connect; undefined, solange sie nicht bekannt sind. */
  limits?: ApplicableLimits | undefined;
  /** Die Grenzen bei FIT-Connect ließen sich nicht abrufen. */
  limitsUnavailable?: boolean;
  onAdd: (files: File[]) => void;
  onRemove: (index: number) => void;
}

/** Ablagefeld mit Dateiauswahl und Liste der gewählten Anhänge. */
export function AttachmentList({
  files,
  limits,
  limitsUnavailable = false,
  onAdd,
  onRemove,
}: AttachmentListProps) {
  const input = useRef<HTMLInputElement>(null);
  const total = files.reduce((sum, f) => sum + f.size, 0);
  const limit = effectiveLimit(limits?.limit);
  const tooLarge = total > limit.maxTotalBytes;
  const tooMany = files.length > limit.maxCount;
  const tooBig = files.filter((f) => f.size > limit.maxFileBytes);

  return (
    <div className="flex flex-col gap-2">
      <button
        type="button"
        onClick={() => input.current?.click()}
        className="flex flex-col items-center gap-1 rounded-lg border-2 border-dashed px-4 py-5 text-sm text-muted-foreground transition-colors hover:border-primary hover:bg-primary/5 hover:text-foreground"
      >
        <FileUp className="size-6" />
        <span>
          Dateien hierher ziehen oder <span className="font-medium text-primary">auswählen</span>
        </span>
        <span className="text-xs">
          Bis {String(limit.maxCount)} Dateien, je höchstens {formatSize(limit.maxFileBytes)},
          zusammen höchstens {formatSize(limit.maxTotalBytes)}
        </span>
        {limitsUnavailable && (
          <span className="text-xs">
            Die Grenzen bei FIT-Connect sind nicht abrufbar, meist fehlt den Zugangsdaten das
            Verwaltungsrecht. Geprüft werden sie beim Senden, bevor etwas übertragen wird.
          </span>
        )}
        {limits && !limits.recipientKnown && (
          <span className="text-xs">
            Die Grenze des Empfängers ist nicht abrufbar. Er nimmt vielleicht weniger an.
          </span>
        )}
      </button>
      <input
        ref={input}
        type="file"
        multiple
        hidden
        onChange={(e) => {
          onAdd([...(e.target.files ?? [])]);
          e.target.value = ''; // dieselbe Datei erneut wählbar
        }}
      />

      {files.length > 0 && (
        <ul className="divide-y rounded-md border">
          {files.map((f, i) => (
            <li
              key={`${f.name}-${String(i)}`}
              className="flex items-center gap-3 px-3 py-2 text-sm"
            >
              <Paperclip className="size-4 shrink-0 text-muted-foreground" />
              <span className="min-w-0 flex-1 truncate">{f.name}</span>
              <span
                className={cn(
                  'shrink-0 text-xs text-muted-foreground',
                  f.size > limit.maxFileBytes && 'font-medium text-destructive',
                )}
              >
                {f.size === 0 ? 'leer' : formatSize(f.size)}
              </span>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                aria-label={`${f.name} entfernen`}
                onClick={() => onRemove(i)}
              >
                <X />
              </Button>
            </li>
          ))}
          <li className="flex justify-between px-3 py-2 text-xs text-muted-foreground">
            <span>
              {files.length} {files.length === 1 ? 'Anhang' : 'Anhänge'}
            </span>
            <span className={cn(tooLarge && 'font-medium text-destructive')}>
              zusammen {formatSize(total)}
            </span>
          </li>
        </ul>
      )}
      {(tooLarge || tooMany) && (
        <p className="text-sm text-destructive">
          {tooMany
            ? `Höchstens ${String(limit.maxCount)} Anhänge.`
            : `Die Anhänge sind zusammen größer als ${formatSize(limit.maxTotalBytes)}.`}
        </p>
      )}
      {tooBig.length > 0 && (
        <p className="text-sm text-destructive">
          Größer als {formatSize(limit.maxFileBytes)}: {tooBig.map((f) => f.name).join(', ')}
        </p>
      )}
      {files.some((f) => f.size === 0) && (
        <p className="text-sm text-destructive">Leere Dateien können nicht angehängt werden.</p>
      )}
    </div>
  );
}

export function attachmentsInvalid(files: File[], limits?: ApplicableLimits): boolean {
  const limit = effectiveLimit(limits?.limit);
  return (
    files.length > limit.maxCount ||
    files.some((f) => f.size === 0 || f.size > limit.maxFileBytes) ||
    files.reduce((sum, f) => sum + f.size, 0) > limit.maxTotalBytes
  );
}
