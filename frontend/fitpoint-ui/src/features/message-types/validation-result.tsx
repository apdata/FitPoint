import { AlertTriangle, CheckCircle2, Info, XCircle } from 'lucide-react';
import type { PayloadValidationResult } from '@/types/api';

/** Ergebnis einer Prüfung: Syntax, Schema und die einzelnen Abweichungen. */
export function ValidationResultView({ result }: { result: PayloadValidationResult }) {
  const summary = !result.wellFormed
    ? { icon: XCircle, tone: 'text-destructive', text: 'Syntaxfehler' }
    : !result.schemaChecked
      ? {
          icon: AlertTriangle,
          tone: 'text-amber-600',
          text: 'Syntax in Ordnung, ohne Schemaprüfung',
        }
      : result.isValid
        ? { icon: CheckCircle2, tone: 'text-green-600', text: 'Gültig nach Schema' }
        : {
            icon: XCircle,
            tone: 'text-destructive',
            text: `${String(result.issues.length)} Abweichung(en) vom Schema`,
          };
  const Icon = summary.icon;

  return (
    <div className="flex flex-col gap-2 rounded-md border p-3 text-sm">
      <div className="flex items-center gap-2 font-medium">
        <Icon className={`size-4 shrink-0 ${summary.tone}`} />
        {summary.text}
        {result.schemaSource && (
          <span className="font-normal text-muted-foreground">· Schema: {result.schemaSource}</span>
        )}
      </div>
      {result.hint && (
        <p className="flex items-start gap-2 text-muted-foreground">
          <Info className="mt-0.5 size-4 shrink-0" />
          {result.hint}
        </p>
      )}
      {result.issues.length > 0 && (
        <ul className="max-h-60 overflow-auto font-mono text-xs">
          {result.issues.map((issue, i) => (
            <li key={i} className="border-t py-1 first:border-0">
              {issue.path && <span className="text-muted-foreground">{issue.path}: </span>}
              {issue.message}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
