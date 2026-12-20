import { FileUp, Plus } from 'lucide-react';
import { useDeferredValue, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { DataTable, type DataTableColumn } from '@/components/common/data-table';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { SearchInput } from '@/components/common/search-input';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { Card } from '@/components/ui/card';
import { Select } from '@/components/ui/select';
import { MessageTypesTabs } from '@/features/message-types/tabs';
import { useBusinessMessages, useSaveBusinessMessage } from '@/hooks/use-business-messages';
import { useMessageTypes } from '@/hooks/use-message-types';
import { formatDateTime } from '@/lib/format';
import { detectFormat } from '@/lib/payload-format';
import type { BusinessMessageListItem } from '@/types/api';

const columns: DataTableColumn<BusinessMessageListItem>[] = [
  {
    header: 'Name',
    cell: (m) => (
      <Link to={`/message-types/${m.id}`} className="font-medium text-primary hover:underline">
        {m.name}
      </Link>
    ),
  },
  { header: 'Nachrichtentyp', cell: (m) => m.messageTypeName ?? '–' },
  {
    header: 'Format',
    cell: (m) => <StatusBadge>{m.format === 'Xml' ? 'XML' : 'JSON'}</StatusBadge>,
  },
  { header: 'Importiert aus', cell: (m) => m.originalFileName ?? '–' },
  { header: 'Geändert', cell: (m) => formatDateTime(m.updatedAt) },
];

/** Maximale Dateigröße für den Import (Zeichen); entspricht der Grenze der API. */
const MaxFileSize = 5_000_000;

export function BusinessMessagesPage() {
  const [search, setSearch] = useState('');
  const [typeId, setTypeId] = useState('');
  const deferredSearch = useDeferredValue(search.trim());
  const { data, error, isPending } = useBusinessMessages(typeId, deferredSearch);
  const types = useMessageTypes();
  const save = useSaveBusinessMessage();
  const navigate = useNavigate();
  const fileInput = useRef<HTMLInputElement>(null);
  const [importError, setImportError] = useState<string | null>(null);

  const importFile = async (file: File) => {
    setImportError(null);
    if (file.size > MaxFileSize) {
      setImportError('Die Datei ist zu groß (höchstens 5 MB).');
      return;
    }
    const content = await file.text();
    save.mutate(
      {
        id: null,
        body: {
          name: file.name.replace(/\.(json|xml)$/i, ''),
          messageTypeId: typeId || null,
          format: detectFormat(file.name, content),
          content,
          originalFileName: file.name,
        },
      },
      { onSuccess: (saved) => void navigate(`/message-types/${saved.id}`) },
    );
  };

  return (
    <div className="flex flex-col gap-4">
      <MessageTypesTabs />
      <div className="flex flex-wrap items-center gap-4">
        <div className="w-80">
          <SearchInput value={search} onValueChange={setSearch} placeholder="Name oder Typ" />
        </div>
        <div className="w-64">
          <Select
            aria-label="Nachrichtentyp"
            value={typeId}
            onChange={(e) => setTypeId(e.target.value)}
          >
            <option value="">Alle Nachrichtentypen</option>
            {types.data?.map((t) => (
              <option key={t.id} value={t.id}>
                {t.name}
              </option>
            ))}
          </Select>
        </div>
        <div className="ml-auto flex gap-2">
          <input
            ref={fileInput}
            type="file"
            accept=".json,.xml,application/json,application/xml,text/xml"
            className="hidden"
            onChange={(e) => {
              const file = e.target.files?.[0];
              e.target.value = '';
              if (file) void importFile(file);
            }}
          />
          <Button
            variant="outline"
            disabled={save.isPending}
            onClick={() => fileInput.current?.click()}
          >
            <FileUp />
            Datei laden
          </Button>
          <Button onClick={() => void navigate('/message-types/new')}>
            <Plus />
            Neue Fachnachricht
          </Button>
        </div>
      </div>

      {importError && <p className="text-sm text-destructive">{importError}</p>}
      {save.error && <ErrorDisplay error={save.error} />}
      {error && <ErrorDisplay error={error} />}

      <Card>
        {isPending && <LoadingOverlay />}
        {data && (
          <DataTable
            columns={columns}
            rows={data}
            getRowKey={(m) => m.id}
            emptyTitle="Noch keine Fachnachrichten gespeichert"
          />
        )}
      </Card>
    </div>
  );
}
