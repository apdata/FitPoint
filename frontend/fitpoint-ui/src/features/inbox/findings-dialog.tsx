import { Plus, X } from 'lucide-react';
import { useState } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import type { Finding, FindingType, MessageAttachment } from '@/types/api';

const findingLabels: Record<FindingType, string> = {
  TechnicalError: 'Technischer Fehler beim Empfänger',
  DecryptionFailed: 'Entschlüsselung nicht möglich',
  DataDecryptionFailed: 'Fachdaten nicht entschlüsselbar',
  DataMalformed: 'Fachdaten nicht lesbar (kein gültiges JSON/XML)',
  DataSchemaViolation: 'Fachdaten passen nicht zum Schema',
  UnsupportedDataSchema: 'Schema der Fachdaten wird nicht unterstützt',
  UnsupportedService: 'Leistung wird nicht angeboten',
  ServiceMismatch: 'Leistung passt nicht zur Einreichung',
  AttachmentDecryptionFailed: 'Anhang nicht entschlüsselbar',
  AttachmentMissing: 'Anhang fehlt',
  AttachmentNotAllowed: 'Inhalt eines Anhangs nicht zulässig',
};

const isAboutAttachment = (type: FindingType) => type.startsWith('Attachment');

interface FindingsDialogProps {
  title: string;
  description: string;
  /** Auswahl; der erste Eintrag ist vorbelegt. */
  types: FindingType[];
  attachments?: MessageAttachment[];
  /** Die Empfangsprüfung hat Fehler gefunden, die mit übermittelt werden können. */
  hasReport?: boolean;
  /** Endgültige Ablehnung: rote Schaltfläche und ausdrückliche Bestätigung. */
  rejecting?: boolean;
  submitLabel: string;
  pendingLabel: string;
  isPending: boolean;
  error: unknown;
  onSubmit: (findings: Finding[], includeReport: boolean) => void;
  onClose: () => void;
}

/** Befunde für den Absender zusammenstellen, zum Annehmen mit Hinweisen und zum Ablehnen. */
export function FindingsDialog({
  title,
  description,
  types,
  attachments = [],
  hasReport = false,
  rejecting = false,
  submitLabel,
  pendingLabel,
  isPending,
  error,
  onSubmit,
  onClose,
}: FindingsDialogProps) {
  const choices = types.filter((t) => !isAboutAttachment(t) || attachments.length > 0);
  const create = (): Finding => ({
    type: choices[0] ?? 'TechnicalError',
    comment: null,
    attachmentId: null,
  });
  const [findings, setFindings] = useState<Finding[]>(() => (hasReport ? [] : [create()]));
  const [includeReport, setIncludeReport] = useState(hasReport);
  const [confirmed, setConfirmed] = useState(!rejecting);

  const change = (index: number, patch: Partial<Finding>) =>
    setFindings(findings.map((f, i) => (i === index ? { ...f, ...patch } : f)));

  return (
    <AlertDialog open onOpenChange={(open) => !open && onClose()}>
      <AlertDialogContent>
        <AlertDialogTitle>{title}</AlertDialogTitle>
        <AlertDialogDescription>{description}</AlertDialogDescription>

        <div className="flex max-h-[45vh] flex-col gap-3 overflow-y-auto p-1">
          {hasReport && (
            <label className="flex items-start gap-2 text-sm">
              <input
                type="checkbox"
                className="mt-0.5"
                checked={includeReport}
                onChange={(e) => setIncludeReport(e.target.checked)}
              />
              Befunde der Empfangsprüfung übermitteln
            </label>
          )}
          {findings.map((finding, index) => (
            // Ohne eigene Kennung; die Reihenfolge ändert sich nur durch Entfernen.
            <div key={index} className="flex flex-col gap-2 rounded-md border p-3">
              <div className="flex gap-2">
                <Select
                  aria-label={`Befund ${String(index + 1)}`}
                  value={finding.type}
                  onChange={(e) => {
                    const type = e.target.value as FindingType; // Optionen aus findingLabels
                    change(index, {
                      type,
                      attachmentId: isAboutAttachment(type)
                        ? (finding.attachmentId ?? attachments[0]?.attachmentId ?? null)
                        : null,
                    });
                  }}
                >
                  {choices.map((type) => (
                    <option key={type} value={type}>
                      {findingLabels[type]}
                    </option>
                  ))}
                </Select>
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  aria-label={`Befund ${String(index + 1)} entfernen`}
                  onClick={() => setFindings(findings.filter((_, i) => i !== index))}
                >
                  <X />
                </Button>
              </div>
              {isAboutAttachment(finding.type) && (
                <Select
                  aria-label={`Anhang zu Befund ${String(index + 1)}`}
                  value={finding.attachmentId ?? ''}
                  onChange={(e) => change(index, { attachmentId: e.target.value })}
                >
                  {attachments.map((a) => (
                    <option key={a.attachmentId} value={a.attachmentId}>
                      {a.fileName ?? a.attachmentId}
                    </option>
                  ))}
                </Select>
              )}
              <Input
                aria-label={`Erläuterung zu Befund ${String(index + 1)}`}
                placeholder="Erläuterung für den Absender (optional)"
                maxLength={1000}
                value={finding.comment ?? ''}
                onChange={(e) => change(index, { comment: e.target.value || null })}
              />
            </div>
          ))}
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="w-fit"
            disabled={findings.length >= 20}
            onClick={() => setFindings([...findings, create()])}
          >
            <Plus />
            Befund hinzufügen
          </Button>
        </div>

        {rejecting && (
          <label className="flex items-start gap-2 text-sm">
            <input
              type="checkbox"
              className="mt-0.5"
              checked={confirmed}
              onChange={(e) => setConfirmed(e.target.checked)}
            />
            Ich habe verstanden, dass die Ablehnung endgültig ist.
          </label>
        )}
        {error !== null && <ErrorDisplay error={error} />}

        <div className="flex justify-end gap-2">
          <AlertDialogCancel>Abbrechen</AlertDialogCancel>
          <Button
            variant={rejecting ? 'destructive' : 'default'}
            disabled={!confirmed || isPending || (findings.length === 0 && !includeReport)}
            onClick={() => onSubmit(findings, includeReport)}
          >
            {isPending ? pendingLabel : submitLabel}
          </Button>
        </div>
      </AlertDialogContent>
    </AlertDialog>
  );
}
