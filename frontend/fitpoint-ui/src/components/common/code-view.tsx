import { useMemo } from 'react';
import { tokenize, type TokenKind } from '@/lib/highlight';
import { cn } from '@/lib/utils';
import type { PayloadFormat } from '@/types/api';

/** Darüber bleibt der Text einfarbig, damit die Anzeige flüssig bleibt. */
const MAX_HIGHLIGHT_LENGTH = 200_000;

const colors: Record<TokenKind, string | undefined> = {
  key: 'text-code-key',
  string: 'text-code-string',
  number: 'text-code-number',
  literal: 'text-code-literal',
  tag: 'text-code-tag',
  comment: 'text-muted-foreground',
  plain: undefined,
};

interface CodeViewProps {
  text: string;
  format: PayloadFormat | null;
  className?: string;
}

/** Zeigt JSON oder XML farbig an; der Text bleibt unverändert und kopierbar. */
export function CodeView({ text, format, className }: CodeViewProps) {
  const tokens = useMemo(
    () => (format === null || text.length > MAX_HIGHLIGHT_LENGTH ? null : tokenize(format, text)),
    [text, format],
  );

  return (
    <pre
      className={cn('overflow-auto rounded-md border bg-muted/40 p-3 font-mono text-xs', className)}
    >
      {tokens === null
        ? text
        : tokens.map((t, i) =>
            t.kind === 'plain' ? (
              t.text
            ) : (
              <span key={i} className={colors[t.kind]}>
                {t.text}
              </span>
            ),
          )}
    </pre>
  );
}
