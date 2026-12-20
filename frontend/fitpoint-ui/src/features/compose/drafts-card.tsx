import { FilePen, Paperclip, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { useDeleteDraft, useDrafts, useOpenDraft } from '@/hooks/use-drafts';
import { formatDateTime } from '@/lib/format';
import type { Draft, DraftListItem } from '@/types/api';

interface DraftsCardProps {
  /** Das Formular enthält Eingaben, die beim Öffnen eines Entwurfs verloren gingen. */
  hasUnsavedInput: boolean;
  onOpen: (draft: Draft) => void;
  onDeleted: (id: string) => void;
}

/** Gespeicherte Entwürfe; ohne Entwürfe unsichtbar. */
export function DraftsCard({ hasUnsavedInput, onOpen, onDeleted }: DraftsCardProps) {
  const { data, error } = useDrafts();
  const load = useOpenDraft();
  const remove = useDeleteDraft();
  const [opening, setOpening] = useState<DraftListItem | null>(null);
  const [deleting, setDeleting] = useState<DraftListItem | null>(null);

  if (error) return <ErrorDisplay error={error} />;
  if (!data || data.length === 0) return null;

  const open = (draft: DraftListItem) => load.mutate(draft.id, { onSuccess: onOpen });

  return (
    <Card>
      <CardHeader>
        <CardTitle>Entwürfe ({data.length})</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        <ul className="divide-y rounded-md border">
          {data.map((d) => (
            <li key={d.id} className="flex items-center gap-3 px-3 py-2 text-sm">
              <FilePen className="size-4 shrink-0 text-muted-foreground" />
              <div className="min-w-0 flex-1">
                <p className="truncate font-medium">{d.title}</p>
                <p className="flex items-center gap-2 text-xs text-muted-foreground">
                  Gespeichert {formatDateTime(d.updatedAt)}
                  {d.attachmentCount > 0 && (
                    <span className="inline-flex items-center gap-0.5">
                      <Paperclip className="size-3" />
                      {d.attachmentCount}
                    </span>
                  )}
                </p>
              </div>
              <Button
                variant="outline"
                size="sm"
                disabled={load.isPending}
                onClick={() => (hasUnsavedInput ? setOpening(d) : open(d))}
              >
                Öffnen
              </Button>
              <Button
                variant="ghost"
                size="icon"
                aria-label={`Entwurf „${d.title}“ löschen`}
                onClick={() => setDeleting(d)}
              >
                <Trash2 />
              </Button>
            </li>
          ))}
        </ul>
        {(load.error ?? remove.error) && <ErrorDisplay error={load.error ?? remove.error} />}
      </CardContent>
      <ConfirmDialog
        open={opening !== null}
        onOpenChange={(isOpen) => !isOpen && setOpening(null)}
        title="Eingaben verwerfen?"
        description="Das Formular enthält Eingaben, die noch nicht als Entwurf gespeichert sind. Beim Öffnen gehen sie verloren."
        confirmLabel="Verwerfen und öffnen"
        onConfirm={() => opening && open(opening)}
      />
      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(isOpen) => !isOpen && setDeleting(null)}
        title="Entwurf löschen?"
        description={`Der Entwurf „${deleting?.title ?? ''}“ wird samt Anhängen endgültig gelöscht.`}
        confirmLabel="Löschen"
        onConfirm={() => {
          if (!deleting) return;
          const { id } = deleting;
          remove.mutate(id, { onSuccess: () => onDeleted(id) });
        }}
      />
    </Card>
  );
}
