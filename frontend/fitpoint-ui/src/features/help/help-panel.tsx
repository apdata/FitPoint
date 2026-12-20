import { X } from 'lucide-react';
import type { ReactNode } from 'react';
import { useLocation } from 'react-router';
import { StatusBadge } from '@/components/common/status-badge';
import { Button } from '@/components/ui/button';
import { glossary } from '@/features/help/glossary';
import { helpTopicFor, type HelpField } from '@/features/help/help-topics';

/** Hilfe zur aktuellen Seite. Steht neben dem Inhalt, damit man beim Ausfüllen mitlesen kann. */
export function HelpPanel({ onClose }: { onClose: () => void }) {
  const { pathname } = useLocation();
  const topic = helpTopicFor(pathname);

  return (
    <aside
      key={topic.title}
      aria-label="Hilfe"
      className="flex w-80 shrink-0 flex-col gap-5 overflow-y-auto border-l bg-card p-5 text-sm"
    >
      <div className="flex items-start justify-between gap-2">
        <h2 className="text-base font-semibold">Hilfe: {topic.title}</h2>
        <Button variant="ghost" size="icon" aria-label="Hilfe schließen" onClick={onClose}>
          <X />
        </Button>
      </div>
      <p>{topic.purpose}</p>
      {topic.steps && (
        <Section title="So geht es">
          <ol className="flex list-decimal flex-col gap-1 pl-5">
            {topic.steps.map((step) => (
              <li key={step}>{step}</li>
            ))}
          </ol>
        </Section>
      )}
      <Section title="Felder und Funktionen">
        {topic.fields.map((field) => (
          <FieldHelp key={field.name} field={field} />
        ))}
      </Section>
      <Section title="Begriffe">
        {topic.terms.map((key) => (
          <details key={key} className="rounded-md border px-3 py-2">
            <summary className="cursor-pointer font-medium">{glossary[key].term}</summary>
            <p className="mt-1 break-words text-muted-foreground">{glossary[key].text}</p>
          </details>
        ))}
      </Section>
    </aside>
  );
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="flex flex-col gap-3">
      <h3 className="text-xs font-semibold uppercase tracking-wide text-muted-foreground">
        {title}
      </h3>
      {children}
    </section>
  );
}

function FieldHelp({ field }: { field: HelpField }) {
  return (
    <div className="flex flex-col gap-0.5 break-words">
      <div className="flex flex-wrap items-center gap-2">
        <span className="font-medium">{field.name}</span>
        {field.need && (
          <StatusBadge tone={field.need === 'Pflicht' ? 'primary' : 'neutral'}>
            {field.need}
          </StatusBadge>
        )}
      </div>
      <p className="text-muted-foreground">{field.text}</p>
      {field.example && (
        <p className="text-xs text-muted-foreground">
          Beispiel: <span className="break-all font-mono">{field.example}</span>
        </p>
      )}
      {field.source && <p className="text-xs text-muted-foreground">Quelle: {field.source}</p>}
    </div>
  );
}
