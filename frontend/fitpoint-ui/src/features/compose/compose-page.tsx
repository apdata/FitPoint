import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router';
import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { ComposeForm } from '@/features/compose/compose-form';
import { DraftsCard } from '@/features/compose/drafts-card';
import { OutboxTable } from '@/features/compose/outbox-table';
import { useMessage } from '@/hooks/use-inbox';
import type { Draft, DraftContent, MessageDetails } from '@/types/api';

/** Vorbelegung für eine weitere Einreichung: alles außer Fachdaten und Anhängen. */
function followUpContent(message: MessageDetails): DraftContent {
  return {
    senderDeliveryPointId: message.deliveryPointId,
    recipientDestinationId: message.recipientDestinationId ?? '',
    serviceIdentifier: message.messageType ?? '',
    serviceName: message.serviceName,
    region: message.region,
    format: message.format ?? 'Json',
    dataSchemaUri: message.dataSchemaUri ?? '',
    data: '',
    subject: message.subject && `Nachreichung: ${message.subject}`.slice(0, 500),
    replySchemaUri: message.hasReplyKey ? (message.replySchemas[0]?.uri ?? null) : null,
    externalReplyChannel: message.externalReplyChannel,
    followUpToMessageId: message.id,
    attachments: [],
  };
}

/** Mit `?vorgang=<Nachricht>` beginnt eine weitere Einreichung in deren Vorgang. */
export function ComposePage() {
  const previousId = useSearchParams()[0].get('vorgang') ?? undefined;
  const navigate = useNavigate();
  const previous = useMessage(previousId);
  const [opened, setOpened] = useState<{ draft: Draft; key: number } | null>(null);
  const [draftId, setDraftId] = useState<string | null>(null);
  const [dirty, setDirty] = useState(false);

  if (previousId && previous.isPending) return <LoadingOverlay />;
  const followUp = previousId && previous.data ? followUpContent(previous.data) : null;

  return (
    <div className="flex max-w-5xl flex-col gap-4">
      {previousId && previous.error && <ErrorDisplay error={previous.error} />}
      <DraftsCard
        hasUnsavedInput={dirty}
        onOpen={(draft) => {
          // Neuer Schlüssel: Das Formular startet mit dem Inhalt des Entwurfs neu.
          setOpened((current) => ({ draft, key: (current?.key ?? 0) + 1 }));
          setDraftId(draft.id);
          void navigate('/compose', { replace: true });
        }}
        onDeleted={(id) => setDraftId((current) => (current === id ? null : current))}
      />
      <ComposeForm
        key={previousId ?? opened?.key ?? 0}
        initial={followUp ?? opened?.draft.content ?? null}
        draftId={draftId}
        onDraftIdChange={setDraftId}
        onDirtyChange={setDirty}
      />
      <OutboxTable />
    </div>
  );
}
