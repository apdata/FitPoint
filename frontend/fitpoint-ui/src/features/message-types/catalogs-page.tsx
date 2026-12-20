import { CloudDownload, FileUp, Library, RefreshCw, Trash2 } from 'lucide-react';
import { useRef, useState, type SyntheticEvent } from 'react';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { MessageTypesTabs } from '@/features/message-types/tabs';
import {
  useCodeLists,
  useDeleteCodeList,
  useDeleteSchema,
  useImportCodeList,
  useLoadCodeLists,
  useSaveSchema,
  useSchemas,
} from '@/hooks/use-catalogs';
import { formatDateTime } from '@/lib/format';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { CodeList, LocalSchema } from '@/types/api';

/** Lokal gespeicherte Schemas und Codelisten. */
export function CatalogsPage() {
  return (
    <div className="flex flex-col gap-4">
      <MessageTypesTabs />
      <SchemasCard />
      <CodeListsCard />
    </div>
  );
}

function SchemasCard() {
  const { data, error, isPending } = useSchemas();
  const save = useSaveSchema();
  const remove = useDeleteSchema();
  const loadLists = useLoadCodeLists();
  const [uri, setUri] = useState('');
  const [deleting, setDeleting] = useState<LocalSchema | null>(null);
  const file = useRef<HTMLInputElement>(null);

  const onLoad = (e: SyntheticEvent): void => {
    e.preventDefault();
    const format = uri.trim().toLowerCase().endsWith('.xsd') ? 'Xml' : 'Json';
    save.mutate({ schemaUri: uri, format, content: null }, { onSuccess: () => setUri('') });
  };

  const onFile = async (selected: File | undefined): Promise<void> => {
    if (!selected) return;
    const format = selected.name.toLowerCase().endsWith('.json') ? 'Json' : 'Xml';
    save.mutate(
      { schemaUri: uri.trim() || null, format, content: await selected.text() },
      { onSuccess: () => setUri('') },
    );
  };

  const columns: DataTableColumn<LocalSchema>[] = [
    {
      header: 'Schema',
      cell: (s) => (
        <div className="min-w-0">
          <p className="font-medium">{s.name}</p>
          <p className="break-all font-mono text-xs text-muted-foreground">{s.schemaUri}</p>
        </div>
      ),
    },
    {
      header: 'Herkunft',
      cell: (s) => (
        <div className="flex flex-col items-start gap-1">
          {s.origin === 'Stored' ? (
            <StatusBadge tone="success">Hinterlegt</StatusBadge>
          ) : (
            <StatusBadge>Geladen</StatusBadge>
          )}
          <span className="whitespace-nowrap text-xs text-muted-foreground">
            {formatDateTime(s.loadedAt)}
          </span>
        </div>
      ),
    },
    {
      header: 'Codelisten',
      cell: (s) =>
        s.codeListCount === 0 ? (
          '–'
        ) : (
          <span title={s.missingCodeLists.join('\n')}>
            {s.codeListCount - s.missingCodeLists.length} von {s.codeListCount}
          </span>
        ),
    },
    {
      header: '',
      cell: (s) => (
        <div className="flex justify-end gap-1">
          {s.missingCodeLists.length > 0 && (
            <Button
              variant="ghost"
              size="sm"
              title="Fehlende Codelisten aus dem FIM-Portal laden"
              disabled={loadLists.isPending}
              onClick={() => loadLists.mutate(s.id)}
            >
              <Library />
              Codelisten laden
            </Button>
          )}
          <Button
            variant="ghost"
            size="icon"
            title="Neu von der Adresse laden und hinterlegen"
            aria-label={`${s.name} neu laden`}
            disabled={save.isPending}
            onClick={() => save.mutate({ schemaUri: s.schemaUri, format: s.format, content: null })}
          >
            <RefreshCw />
          </Button>
          <Button
            variant="ghost"
            size="icon"
            title="Löschen"
            aria-label={`${s.name} löschen`}
            onClick={() => setDeleting(s)}
          >
            <Trash2 />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <Card>
      <CardHeader>
        <CardTitle>Schemas</CardTitle>
        <CardDescription>
          Liefern die Feldnamen für die lesbare Ansicht und prüfen Fachdaten. Hinterlegte
          JSON-Schemas nutzt auch das FIT-Connect-SDK, sodass Senden und Empfangen nicht von der
          Schema-Adresse abhängen.
        </CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <form onSubmit={onLoad} className="flex flex-wrap items-start gap-2">
          <div className="min-w-72 flex-1">
            <Field
              label="Adresse des Schemas (URI)"
              htmlFor="cat-uri"
              errors={fieldErrors(save.error, 'schemaUri') ?? fieldErrors(save.error, 'content')}
            >
              <Input
                id="cat-uri"
                className="font-mono"
                placeholder="https://…"
                value={uri}
                onChange={(e) => setUri(e.target.value)}
              />
            </Field>
          </div>
          <div className="flex gap-2 pt-6">
            <Button type="submit" disabled={save.isPending || !uri.trim()}>
              <CloudDownload />
              Von der Adresse laden
            </Button>
            <Button
              type="button"
              variant="outline"
              title="Ohne Adresse gilt bei JSON die $id aus der Datei"
              disabled={save.isPending}
              onClick={() => file.current?.click()}
            >
              <FileUp />
              Aus Datei
            </Button>
          </div>
          <input
            ref={file}
            type="file"
            hidden
            accept=".json,.xsd"
            onChange={(e) => {
              void onFile(e.target.files?.[0]);
              e.target.value = ''; // dieselbe Datei erneut wählbar
            }}
          />
        </form>
        {save.error && !(save.error instanceof ApiError && save.error.errors) && (
          <ErrorDisplay error={save.error} />
        )}
        {(error ?? loadLists.error ?? remove.error) && (
          <ErrorDisplay error={error ?? loadLists.error ?? remove.error} />
        )}
        {loadLists.data && (
          <p className="text-sm text-muted-foreground">
            {loadLists.data.loaded} Codelisten geladen.
            {loadLists.data.missing.length > 0 &&
              ` Nicht im FIM-Portal: ${loadLists.data.missing.join(', ')}`}
          </p>
        )}
        {isPending && <LoadingOverlay />}
        {data && (
          <DataTable
            columns={columns}
            rows={data}
            getRowKey={(s) => s.id}
            emptyTitle="Noch keine Schemas gespeichert"
          />
        )}
      </CardContent>
      {deleting && (
        <ConfirmDialog
          open
          onOpenChange={(open) => !open && setDeleting(null)}
          title="Schema löschen?"
          description={`„${deleting.name}“ wird aus der lokalen Datenbank gelöscht. Bei Bedarf lädt FitPoint es wieder von seiner Adresse.`}
          confirmLabel="Löschen"
          onConfirm={() => remove.mutate(deleting.id, { onSuccess: () => setDeleting(null) })}
        />
      )}
    </Card>
  );
}

function CodeListsCard() {
  const { data, error, isPending } = useCodeLists();
  const importList = useImportCodeList();
  const remove = useDeleteCodeList();
  const file = useRef<HTMLInputElement>(null);
  const importErrors = fieldErrors(importList.error, 'content');

  const columns: DataTableColumn<CodeList>[] = [
    { header: 'URN', cell: (c) => <span className="break-all font-mono text-xs">{c.urn}</span> },
    { header: 'Version', cell: (c) => <span className="whitespace-nowrap">{c.version}</span> },
    { header: 'Werte', cell: (c) => c.entryCount },
    {
      header: 'Geladen',
      cell: (c) => (
        <span title={c.sourceUrl ?? undefined}>
          {formatDateTime(c.loadedAt)} {c.sourceUrl ? '(FIM-Portal)' : '(Datei)'}
        </span>
      ),
    },
    {
      header: '',
      cell: (c) => (
        <div className="flex justify-end">
          <Button
            variant="ghost"
            size="icon"
            title="Löschen"
            aria-label={`${c.urn} löschen`}
            disabled={remove.isPending}
            onClick={() => remove.mutate(c.id)}
          >
            <Trash2 />
          </Button>
        </div>
      ),
    },
  ];

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-2">
        <div>
          <CardTitle>Codelisten</CardTitle>
          <CardDescription>
            Klartexte zu Schlüsseln wie „001“. Sie kommen aus dem FIM-Portal oder aus einer
            Genericode-Datei.
          </CardDescription>
        </div>
        <Button
          variant="outline"
          disabled={importList.isPending}
          onClick={() => file.current?.click()}
        >
          <FileUp />
          Genericode-Datei importieren
        </Button>
        <input
          ref={file}
          type="file"
          hidden
          accept=".xml"
          onChange={(e) => {
            void e.target.files?.[0]?.text().then((content) => importList.mutate(content));
            e.target.value = ''; // dieselbe Datei erneut wählbar
          }}
        />
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        {importErrors?.map((m) => (
          <p key={m} className="text-sm text-destructive">
            {m}
          </p>
        ))}
        {importList.error && !importErrors && <ErrorDisplay error={importList.error} />}
        {(error ?? remove.error) && <ErrorDisplay error={error ?? remove.error} />}
        {isPending && <LoadingOverlay />}
        {data && (
          <DataTable
            columns={columns}
            rows={data}
            getRowKey={(c) => c.id}
            emptyTitle="Noch keine Codelisten gespeichert"
          />
        )}
      </CardContent>
    </Card>
  );
}
