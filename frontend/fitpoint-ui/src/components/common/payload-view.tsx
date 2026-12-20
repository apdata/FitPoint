import { BookOpenText, CloudDownload, Code } from 'lucide-react';
import { useState } from 'react';
import { CodeView } from '@/components/common/code-view';
import { ErrorDisplay } from '@/components/common/error-display';
import { Button } from '@/components/ui/button';
import { useLoadCodeLists, useReadablePayload } from '@/hooks/use-catalogs';
import { prettyPrint } from '@/lib/payload-format';
import { cn } from '@/lib/utils';
import type { PayloadFormat, ReadableNode } from '@/types/api';

interface PayloadViewProps {
  content: string;
  format: PayloadFormat;
  schemaUri: string | null;
  className?: string;
}

/**
 * Fachdaten mit Umschalter zwischen „Lesbar“ (Feldnamen und Katalogwerte im Klartext) und „Original“.
 * Die lesbare Ansicht dient nur der Anzeige.
 */
export function PayloadView({ content, format, schemaUri, className }: PayloadViewProps) {
  const [readable, setReadable] = useState(false);

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <div
        role="group"
        aria-label="Ansicht der Fachdaten"
        className="flex w-fit rounded-md border p-0.5"
      >
        <Button
          type="button"
          size="sm"
          variant={readable ? 'default' : 'ghost'}
          aria-pressed={readable}
          onClick={() => setReadable(true)}
        >
          <BookOpenText />
          Lesbar
        </Button>
        <Button
          type="button"
          size="sm"
          variant={readable ? 'ghost' : 'default'}
          aria-pressed={!readable}
          onClick={() => setReadable(false)}
        >
          <Code />
          Original
        </Button>
      </div>
      {readable ? (
        <ReadableView
          content={content}
          format={format}
          schemaUri={schemaUri}
          className={className}
        />
      ) : (
        <CodeView
          text={prettyPrint(content, format)}
          format={format}
          {...(className && { className })}
        />
      )}
    </div>
  );
}

function ReadableView({
  content,
  format,
  schemaUri,
  className,
}: Omit<PayloadViewProps, 'className'> & { className: string | undefined }) {
  const { data, error, isPending } = useReadablePayload(format, content, schemaUri, true);
  const load = useLoadCodeLists();

  if (isPending) return <p className="text-sm text-muted-foreground">Lade Beschriftungen …</p>;
  if (error) return <ErrorDisplay error={error} />;
  if (data.hint) return <p className="text-sm text-muted-foreground">{data.hint}</p>;
  const { schemaId, missingCodeLists } = data;

  return (
    <div className="flex min-w-0 flex-col gap-2">
      {missingCodeLists.length > 0 && schemaId && (
        <div className="flex flex-wrap items-center gap-3 rounded-md border bg-muted/40 p-3 text-sm">
          <div className="min-w-0 flex-1">
            <p>
              {load.data
                ? 'Diese Codelisten gibt es im FIM-Portal nicht. Die Werte bleiben als Schlüssel stehen:'
                : 'Für einige Werte fehlen die Codelisten:'}
            </p>
            <p className="break-all font-mono text-xs text-muted-foreground">
              {missingCodeLists.map((urn) => urn.split(':').at(-1)).join(', ')}
            </p>
          </div>
          {!load.data && (
            <Button
              type="button"
              variant="outline"
              size="sm"
              title="Fragt nur nach dem Schema und den Listen; die Fachdaten bleiben hier."
              disabled={load.isPending}
              onClick={() => load.mutate(schemaId)}
            >
              <CloudDownload />
              {load.isPending ? 'Lade …' : 'Aus dem FIM-Portal laden'}
            </Button>
          )}
        </div>
      )}
      {load.error && <ErrorDisplay error={load.error} />}
      <div className={cn('overflow-auto rounded-md border p-3 text-sm', className)}>
        <NodeList nodes={data.nodes} />
      </div>
    </div>
  );
}

function NodeList({ nodes }: { nodes: ReadableNode[] }) {
  return (
    <dl className="flex flex-col gap-1.5">
      {nodes.map((node) =>
        node.value === null ? (
          <div key={node.key}>
            <dt className="font-medium">
              <NodeLabel node={node} />
            </dt>
            <dd className="mt-1 border-l-2 pl-3">
              {node.children.length > 0 ? (
                <NodeList nodes={node.children} />
              ) : (
                <span className="text-muted-foreground">leer</span>
              )}
            </dd>
          </div>
        ) : (
          <div key={node.key} className="grid gap-x-4 sm:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
            <dt className="text-muted-foreground">
              <NodeLabel node={node} />
            </dt>
            <dd className="break-words">
              {node.valueLabel ?? (node.value === '' ? '–' : node.value)}
              {node.valueLabel !== null && (
                <span className="ml-2 font-mono text-xs text-muted-foreground">{node.value}</span>
              )}
            </dd>
          </div>
        ),
      )}
    </dl>
  );
}

/** Name aus dem Schema; die Kennung bleibt immer sichtbar. */
function NodeLabel({ node }: { node: ReadableNode }) {
  return node.label === null ? (
    <span className="font-mono text-xs">{node.key}</span>
  ) : (
    <>
      {node.label}
      <span className="ml-2 font-mono text-xs font-normal text-muted-foreground">{node.key}</span>
    </>
  );
}
