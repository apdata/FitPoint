import {
  CheckCheck,
  Eye,
  FileUp,
  Link2,
  MapPin,
  Save,
  Search,
  Send,
  WandSparkles,
} from 'lucide-react';
import { useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { ConnectionBadge } from '@/components/common/connection-badge';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Textarea } from '@/components/ui/textarea';
import {
  AttachmentList,
  FileDropArea,
  attachmentsInvalid,
} from '@/features/compose/attachment-drop-zone';
import { MessageStatusBadge } from '@/features/compose/message-status-badge';
import { PreviewDialog } from '@/features/compose/preview-dialog';
import { RecipientSearchDialog } from '@/features/compose/recipient-search-dialog';
import { RecipientServices } from '@/features/compose/recipient-services';
import { ReplyChannelSection, type ReplyChoice } from '@/features/compose/reply-channel-section';
import { ValidationResultView } from '@/features/message-types/validation-result';
import { useBusinessMessages, useValidatePayload } from '@/hooks/use-business-messages';
import { useApplicableLimits } from '@/hooks/use-attachment-limits';
import { useDeliveryPoints } from '@/hooks/use-delivery-points';
import { useDeleteDraft, useSaveDraft } from '@/hooks/use-drafts';
import { useMessageTypes } from '@/hooks/use-message-types';
import { useRecipientLookup, useSendMessage } from '@/hooks/use-outbox';
import { FIT_CONNECT_CHANNEL, externalChannelNames } from '@/lib/reply-channels';
import { readAttachments, toFiles } from '@/lib/files';
import { detectFormat, formatPayload } from '@/lib/payload-format';
import { api } from '@/services/api';
import { ApiError, fieldErrors } from '@/services/api-client';
import type {
  DraftContent,
  PayloadFormat,
  PublicServiceInfo,
  SendAttachment,
  SendMessage,
  SubmissionSchema,
} from '@/types/api';

const emptyForm: SendMessage = {
  senderDeliveryPointId: '',
  recipientDestinationId: '',
  serviceIdentifier: '',
  serviceName: '',
  region: '',
  format: 'Json',
  dataSchemaUri: '',
  data: '',
  subject: '',
  replySchemaUri: null,
  externalReplyChannel: null,
  followUpToMessageId: null,
};

function orNull(value: string | null): string | null {
  return value && value.trim() !== '' ? value.trim() : null;
}

interface ComposeFormProps {
  /** Inhalt eines geöffneten Entwurfs; null beginnt leer. */
  initial: DraftContent | null;
  /** Entwurf, in den „Entwurf speichern“ schreibt; null legt einen neuen an. */
  draftId: string | null;
  onDraftIdChange: (id: string | null) => void;
  onDirtyChange: (dirty: boolean) => void;
}

function toForm(content: DraftContent | null): SendMessage {
  if (content === null) return emptyForm;
  // Fehlende Angaben kommen als null; Eingabefelder brauchen Text.
  return {
    ...emptyForm,
    senderDeliveryPointId: content.senderDeliveryPointId ?? '',
    recipientDestinationId: content.recipientDestinationId ?? '',
    serviceIdentifier: content.serviceIdentifier ?? '',
    serviceName: content.serviceName ?? '',
    region: content.region ?? '',
    format: content.format,
    dataSchemaUri: content.dataSchemaUri ?? '',
    data: content.data ?? '',
    subject: content.subject ?? '',
    replySchemaUri: content.replySchemaUri,
    externalReplyChannel: content.externalReplyChannel ?? null,
    followUpToMessageId: content.followUpToMessageId ?? null,
  };
}

export function ComposeForm({
  initial,
  draftId,
  onDraftIdChange,
  onDirtyChange,
}: ComposeFormProps) {
  const { data: deliveryPoints } = useDeliveryPoints('', false);
  const [form, setForm] = useState<SendMessage>(() => toForm(initial));
  const lookup = useRecipientLookup();
  const send = useSendMessage();
  const err = send.error;
  const [messageTypeId, setMessageTypeId] = useState('');
  const [notice, setNotice] = useState<string | null>(null);
  const [files, setFiles] = useState<File[]>(() => toFiles(initial?.attachments ?? []));
  // Zuletzt gespeicherter oder gesendeter Stand, um ungesicherte Eingaben zu erkennen.
  const [saved, setSaved] = useState({ form, files });
  const [previewOpen, setPreviewOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const saveDraft = useSaveDraft();
  const deleteDraft = useDeleteDraft();
  const dirty = form !== saved.form || files !== saved.files;
  useEffect(() => onDirtyChange(dirty), [dirty, onDirtyChange]);
  const [readError, setReadError] = useState<unknown>(null);
  const addFiles = (added: File[]) => setFiles((current) => [...current, ...added]);
  const types = useMessageTypes();
  const templates = useBusinessMessages(messageTypeId, '');
  const validate = useValidatePayload();
  const { reset } = validate;
  useEffect(() => reset(), [form.data, form.format, form.dataSchemaUri, reset]);

  const selectType = (id: string) => {
    setMessageTypeId(id);
    const type = types.data?.find((t) => t.id === id);
    if (!type) return;
    setForm({
      ...form,
      serviceIdentifier: type.serviceIdentifier,
      serviceName: type.serviceName ?? form.serviceName,
      format: type.format,
      dataSchemaUri: type.schemaUri ?? form.dataSchemaUri,
    });
  };

  const loadTemplate = async (id: string) => {
    if (!id) return;
    const template = await api.getBusinessMessage(id);
    setForm((f) => ({ ...f, data: template.content, format: template.format }));
    setNotice(`Fachdaten aus „${template.name}“ übernommen.`);
  };

  const dataFileInput = useRef<HTMLInputElement>(null);
  const loadDataFile = async (dropped: File[]) => {
    const [file] = dropped;
    if (!file) return;
    if (dropped.length > 1 || !/\.(json|xml)$/i.test(file.name)) {
      setNotice('Als Fachdaten geht nur eine einzelne JSON- oder XML-Datei.');
      return;
    }
    let content: string;
    try {
      content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
    } catch {
      // Sonst gingen Umlaute aus anders kodierten Dateien unbemerkt verloren.
      setNotice(`„${file.name}“ ist nicht lesbar oder nicht UTF-8-kodiert.`);
      return;
    }
    setForm((f) => ({ ...f, data: content, format: detectFormat(file.name, content) }));
    setNotice(`Fachdaten aus „${file.name}“ übernommen.`);
  };

  const formatData = () => {
    const result = formatPayload(form.format, form.data);
    if (result.ok) {
      setForm({ ...form, data: result.text });
      setNotice(null);
    } else setNotice(result.error);
  };
  const senderId = form.senderDeliveryPointId || deliveryPoints?.[0]?.id || '';
  const sender = deliveryPoints?.find((d) => d.id === senderId);
  const isOnlineService = sender?.type === 'OnlineService';

  // Nur ein Prüfergebnis zum aktuell eingetragenen Empfänger zählt.
  const recipientId = form.recipientDestinationId.trim().toLowerCase();
  const recipient = lookup.data?.destinationId === recipientId ? lookup.data : undefined;
  const offered =
    recipient?.services.filter((s) => s.identifier === form.serviceIdentifier.trim()) ?? [];
  const offeredChannels = offered.length > 0 ? offered.flatMap((s) => s.replyChannels) : undefined;
  const isOffered = (name: string) => !offeredChannels || offeredChannels.includes(name);
  const replySchemaUri =
    isOnlineService && isOffered(FIT_CONNECT_CHANNEL) ? form.replySchemaUri : null;
  const externalReplyChannel =
    form.externalReplyChannel && isOffered(externalChannelNames[form.externalReplyChannel.type])
      ? form.externalReplyChannel
      : null;

  const { data: limits, isError: limitsUnavailable } = useApplicableLimits(senderId, recipientId);
  // In einen bestehenden Vorgang geht es nur vom selben Absender an denselben Empfänger.
  const isFollowUp = form.followUpToMessageId !== null;

  const canSend = !send.isPending && senderId !== '' && !attachmentsInvalid(files, limits);
  const recipientName =
    recipient !== undefined
      ? recipient.name
      : (deliveryPoints?.find((d) => d.destinationId === form.recipientDestinationId.trim())
          ?.name ?? null);

  // Einreichungen nehmen nur Verwaltungs-Zustellpunkte entgegen.
  const ownRecipients = deliveryPoints?.filter((d) => d.type === 'Administration') ?? [];
  const ownRecipient = ownRecipients.find(
    (d) => d.destinationId === form.recipientDestinationId.trim().toLowerCase(),
  );

  const applyService = (service: PublicServiceInfo, schema: SubmissionSchema | undefined) =>
    setForm((f) => ({
      ...f,
      serviceIdentifier: service.identifier,
      region: service.regions.length === 1 ? (service.regions[0] ?? '') : f.region,
      dataSchemaUri: schema?.uri ?? f.dataSchemaUri,
      format: schema?.format ?? f.format,
      replySchemaUri:
        f.replySchemaUri === null ? null : (service.replySchemas[0]?.uri ?? f.replySchemaUri),
    }));

  /**
   * Prüft den gewählten Zustellpunkt gleich und übernimmt die gesuchte Leistung;
   * ohne Vorgabe nur, wenn es genau eine gibt.
   */
  const selectRecipient = (destinationId: string, wanted?: string): void => {
    setForm({ ...form, recipientDestinationId: destinationId });
    lookup.reset();
    if (!destinationId || !senderId) return;
    lookup.mutate(
      { senderId, destinationId },
      {
        onSuccess: ({ services }) => {
          // Gesucht wird mit URN oder bloßem Leistungsschlüssel.
          const candidates = wanted
            ? services.filter((s) => s.identifier.split(':').at(-1) === wanted.split(':').at(-1))
            : services;
          const [service] = candidates;
          if (candidates.length === 1 && service && service.submissionSchemas.length <= 1) {
            applyService(service, service.submissionSchemas[0]);
          }
        },
      },
    );
  };

  const onLookup = (): void => {
    lookup.mutate({ senderId, destinationId: form.recipientDestinationId.trim() });
  };

  /** Ein noch nicht geprüfter Empfänger wird beim Wählen eines Antwortkanals geprüft. */
  const changeReplyChoice = (choice: ReplyChoice): void => {
    setForm({
      ...form,
      replySchemaUri: choice === 'FitConnect' ? form.dataSchemaUri : null,
      externalReplyChannel:
        choice === 'none' || choice === 'FitConnect'
          ? null
          : {
              type: choice,
              address: '',
              pgpPublicKey: null,
              deliveryTicket: null,
              reference: null,
              host: null,
              useStatusMonitor: false,
            },
    });
    if (choice !== 'none' && senderId && recipientId && !recipient && !lookup.isPending) onLookup();
  };

  const readFiles = async (): Promise<SendAttachment[] | null> => {
    setReadError(null);
    try {
      return await readAttachments(files);
    } catch (error) {
      setReadError(error);
      return null;
    }
  };

  const onSaveDraft = async (): Promise<void> => {
    const attachments = await readFiles();
    if (attachments === null) return;
    saveDraft.mutate(
      { id: draftId, content: { ...form, senderDeliveryPointId: senderId, attachments } },
      {
        onSuccess: (draft) => {
          onDraftIdChange(draft.id);
          setSaved({ form, files });
        },
      },
    );
  };

  const submit = async (): Promise<void> => {
    const attachments = await readFiles();
    if (attachments === null) return;
    saveDraft.reset();
    send.mutate(
      {
        ...form,
        senderDeliveryPointId: senderId,
        recipientDestinationId: form.recipientDestinationId.trim(),
        serviceName: orNull(form.serviceName),
        region: orNull(form.region),
        subject: orNull(form.subject),
        replySchemaUri: orNull(replySchemaUri),
        externalReplyChannel,
        attachments,
      },
      {
        onSuccess: (sent) => {
          // Auch eine fehlgeschlagene Nachricht ist gespeichert; der Entwurf bleibt dann trotzdem erhalten.
          if (sent.status === 'Failed') return;
          const noFiles: File[] = [];
          setFiles(noFiles);
          setSaved({ form, files: noFiles });
          if (draftId !== null) {
            deleteDraft.mutate(draftId);
            onDraftIdChange(null);
          }
        },
      },
    );
  };

  return (
    <form
      onSubmit={(e: SyntheticEvent) => {
        e.preventDefault();
        void submit();
      }}
    >
      <FileDropArea onFiles={addFiles}>
        <Card>
          <CardHeader>
            <CardTitle>{draftId === null ? 'Neue Einreichung' : 'Entwurf bearbeiten'}</CardTitle>
            <CardDescription>
              Versand über FIT-Connect mit den Zugangsdaten des Absenders. Die Fachdaten müssen zum
              Schema passen, das der Empfänger für die Leistung angibt.
            </CardDescription>
          </CardHeader>
          <CardContent className="grid gap-5 md:grid-cols-2">
            {isFollowUp && (
              <div className="flex flex-wrap items-center gap-3 rounded-md border border-primary/40 bg-primary/5 p-3 text-sm md:col-span-2">
                <Link2 className="size-4 text-primary" />
                <span className="min-w-0 flex-1">
                  Weitere Einreichung in einem bestehenden Vorgang. Absender und Empfänger stehen
                  fest.
                </span>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setForm({ ...form, followUpToMessageId: null })}
                >
                  Als neuen Vorgang senden
                </Button>
                {fieldErrors(err, 'followUpToMessageId')?.map((m) => (
                  <p key={m} className="w-full text-destructive">
                    {m}
                  </p>
                ))}
              </div>
            )}
            <Field
              label="Absender"
              htmlFor="c-sender"
              errors={fieldErrors(err, 'senderDeliveryPointId')}
            >
              <Select
                id="c-sender"
                value={senderId}
                disabled={isFollowUp}
                onChange={(e) => setForm({ ...form, senderDeliveryPointId: e.target.value })}
              >
                {deliveryPoints?.length === 0 && (
                  <option value="">Kein aktiver Zustellpunkt</option>
                )}
                {deliveryPoints?.map((d) => (
                  <option key={d.id} value={d.id}>
                    {d.name}
                  </option>
                ))}
              </Select>
              {sender && (
                <div className="flex items-center gap-2 text-xs text-muted-foreground">
                  Versand über
                  <ConnectionBadge environment={sender.environment} />
                </div>
              )}
            </Field>

            <Field
              label="Empfänger (Destination-ID)"
              htmlFor="c-recipient"
              errors={fieldErrors(err, 'recipientDestinationId')}
            >
              {ownRecipients.length > 0 && !isFollowUp && (
                <Select
                  aria-label="Eigenen Zustellpunkt als Empfänger wählen"
                  id="c-own-recipient"
                  value={ownRecipient?.destinationId ?? ''}
                  onChange={(e) => selectRecipient(e.target.value)}
                >
                  <option value="">Andere Destination-ID eingeben</option>
                  {ownRecipients.map((d) => (
                    <option key={d.id} value={d.destinationId}>
                      {d.name}
                    </option>
                  ))}
                </Select>
              )}
              <div className="flex gap-2">
                <Input
                  id="c-recipient"
                  className="font-mono"
                  readOnly={isFollowUp}
                  placeholder="00000000-0000-0000-0000-000000000000"
                  value={form.recipientDestinationId}
                  onChange={(e) => setForm({ ...form, recipientDestinationId: e.target.value })}
                />
                <Button
                  type="button"
                  variant="outline"
                  disabled={
                    !senderId || form.recipientDestinationId.trim() === '' || lookup.isPending
                  }
                  onClick={onLookup}
                >
                  <Search />
                  Prüfen
                </Button>
              </div>
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="w-fit"
                disabled={!senderId || isFollowUp}
                onClick={() => setSearchOpen(true)}
              >
                <MapPin />
                Nach Leistung und Ort suchen
              </Button>
            </Field>

            {(lookup.data ?? lookup.error) && (
              <div className="md:col-span-2">
                {lookup.error && <ErrorDisplay error={lookup.error} />}
                {lookup.data && (
                  <RecipientServices destination={lookup.data} onSelect={applyService} />
                )}
              </div>
            )}

            <Field label="Nachrichtentyp (optional)" htmlFor="c-type">
              <Select
                id="c-type"
                value={messageTypeId}
                onChange={(e) => selectType(e.target.value)}
              >
                <option value="">Ohne Nachrichtentyp</option>
                {types.data?.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name}
                  </option>
                ))}
              </Select>
            </Field>
            <Field label="Gespeicherte Fachnachricht laden (optional)" htmlFor="c-template">
              <Select id="c-template" value="" onChange={(e) => void loadTemplate(e.target.value)}>
                <option value="">
                  {templates.data?.length === 0 ? 'Keine gespeichert' : 'Fachnachricht wählen …'}
                </option>
                {templates.data?.map((t) => (
                  <option key={t.id} value={t.id}>
                    {t.name}
                  </option>
                ))}
              </Select>
            </Field>

            <Field
              label="Leistung (URN)"
              htmlFor="c-service"
              errors={fieldErrors(err, 'serviceIdentifier')}
            >
              <Input
                id="c-service"
                className="font-mono"
                placeholder="urn:de:fim:leika:leistung:…"
                value={form.serviceIdentifier}
                onChange={(e) => setForm({ ...form, serviceIdentifier: e.target.value })}
              />
            </Field>
            <Field
              label="Name der Leistung (optional)"
              htmlFor="c-service-name"
              errors={fieldErrors(err, 'serviceName')}
            >
              <Input
                id="c-service-name"
                value={form.serviceName ?? ''}
                onChange={(e) => setForm({ ...form, serviceName: e.target.value })}
              />
            </Field>
            <Field label="Region (optional)" htmlFor="c-region" errors={fieldErrors(err, 'region')}>
              <Input
                id="c-region"
                placeholder="z. B. DE03457014"
                value={form.region ?? ''}
                onChange={(e) => setForm({ ...form, region: e.target.value })}
              />
            </Field>
            <Field
              label="Lokaler Betreff (optional)"
              htmlFor="c-subject"
              errors={fieldErrors(err, 'subject')}
            >
              <Input
                id="c-subject"
                value={form.subject ?? ''}
                onChange={(e) => setForm({ ...form, subject: e.target.value })}
              />
            </Field>
            <Field label="Format" htmlFor="c-format" errors={fieldErrors(err, 'format')}>
              <Select
                id="c-format"
                value={form.format}
                onChange={(e) =>
                  setForm({ ...form, format: e.target.value === 'Xml' ? 'Xml' : 'Json' })
                }
              >
                <option value={'Json' satisfies PayloadFormat}>JSON</option>
                <option value={'Xml' satisfies PayloadFormat}>XML</option>
              </Select>
            </Field>
            <Field
              label="Schema der Fachdaten (URI)"
              htmlFor="c-schema"
              errors={fieldErrors(err, 'dataSchemaUri')}
            >
              <Input
                id="c-schema"
                className="font-mono"
                value={form.dataSchemaUri}
                onChange={(e) => setForm({ ...form, dataSchemaUri: e.target.value })}
              />
            </Field>
            <div className="md:col-span-2">
              <Field label="Fachdaten" htmlFor="c-data" errors={fieldErrors(err, 'data')}>
                <FileDropArea
                  label="Loslassen, um die Fachdaten zu laden"
                  onFiles={(dropped) => void loadDataFile(dropped)}
                >
                  <Textarea
                    id="c-data"
                    rows={12}
                    spellCheck={false}
                    className="font-mono text-xs"
                    placeholder="JSON oder XML eingeben, einfügen oder eine Datei hierher ziehen"
                    value={form.data}
                    onChange={(e) => setForm({ ...form, data: e.target.value })}
                  />
                </FileDropArea>
              </Field>
            </div>
            <div className="flex flex-col gap-2 md:col-span-2">
              <div className="flex flex-wrap gap-2">
                <input
                  ref={dataFileInput}
                  type="file"
                  accept=".json,.xml,application/json,application/xml,text/xml"
                  hidden
                  onChange={(e) => {
                    void loadDataFile([...(e.target.files ?? [])]);
                    e.target.value = ''; // dieselbe Datei erneut wählbar
                  }}
                />
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => dataFileInput.current?.click()}
                >
                  <FileUp />
                  Datei laden
                </Button>
                <Button type="button" variant="outline" disabled={!form.data} onClick={formatData}>
                  <WandSparkles />
                  Formatieren
                </Button>
                <Button
                  type="button"
                  variant="outline"
                  disabled={!form.data || validate.isPending}
                  onClick={() =>
                    validate.mutate({
                      format: form.format,
                      content: form.data,
                      messageTypeId: messageTypeId || null,
                      schemaUri: form.dataSchemaUri.trim() || null,
                    })
                  }
                >
                  <CheckCheck />
                  {validate.isPending ? 'Prüfe …' : 'Validieren'}
                </Button>
              </div>
              {notice && <p className="text-sm text-muted-foreground">{notice}</p>}
              {validate.error && <ErrorDisplay error={validate.error} />}
              {validate.data && <ValidationResultView result={validate.data} />}
            </div>

            <ReplyChannelSection
              choice={
                form.externalReplyChannel?.type ??
                (isOnlineService && form.replySchemaUri !== null ? 'FitConnect' : 'none')
              }
              allowFitConnect={isOnlineService}
              offered={offeredChannels}
              schemaUri={form.replySchemaUri}
              external={form.externalReplyChannel}
              error={err}
              onChoice={changeReplyChoice}
              onSchemaUriChange={(uri) => setForm({ ...form, replySchemaUri: uri })}
              onExternalChange={(channel) => setForm({ ...form, externalReplyChannel: channel })}
            />

            <div className="flex flex-col gap-2 md:col-span-2">
              <p className="text-sm font-medium">Anhänge</p>
              <AttachmentList
                files={files}
                limits={limits}
                limitsUnavailable={limitsUnavailable}
                onAdd={addFiles}
                onRemove={(index) => setFiles((current) => current.filter((_, i) => i !== index))}
              />
              {fieldErrors(err, 'attachments')?.map((m) => (
                <p key={m} className="text-sm text-destructive">
                  {m}
                </p>
              ))}
              {readError !== null && <ErrorDisplay error={readError} />}
            </div>

            {err instanceof ApiError && !err.errors && (
              <div className="md:col-span-2">
                <ErrorDisplay error={err} />
              </div>
            )}
            {send.data && (
              <div className="flex flex-wrap items-center gap-2 text-sm md:col-span-2">
                <MessageStatusBadge status={send.data.status} />
                {send.data.status === 'Failed' ? (
                  <span className="text-destructive">{send.data.lastError}</span>
                ) : (
                  <span>
                    Submission-ID{' '}
                    <span className="font-mono text-xs">{send.data.submissionId}</span>
                  </span>
                )}
              </div>
            )}
            {saveDraft.error && (
              <div className="md:col-span-2">
                <ErrorDisplay error={saveDraft.error} />
              </div>
            )}
            <div className="flex flex-wrap items-center justify-end gap-2 md:col-span-2">
              {saveDraft.isSuccess && !dirty && (
                <span className="text-sm text-success">Entwurf gespeichert</span>
              )}
              <Button
                type="button"
                variant="outline"
                disabled={saveDraft.isPending || attachmentsInvalid(files)}
                onClick={() => void onSaveDraft()}
              >
                <Save />
                {saveDraft.isPending ? 'Speichere …' : 'Entwurf speichern'}
              </Button>
              <Button type="button" variant="outline" onClick={() => setPreviewOpen(true)}>
                <Eye />
                Vorschau
              </Button>
              <Button type="submit" disabled={!canSend}>
                <Send />
                {send.isPending ? 'Sende …' : 'Senden'}
              </Button>
            </div>
          </CardContent>
        </Card>
      </FileDropArea>
      {searchOpen && (
        <RecipientSearchDialog
          senderId={senderId}
          initialService={form.serviceIdentifier}
          onClose={() => setSearchOpen(false)}
          onSelect={(destinationId, service) => {
            setSearchOpen(false);
            selectRecipient(destinationId, service);
          }}
        />
      )}
      {previewOpen && (
        <PreviewDialog
          message={{ ...form, replySchemaUri, externalReplyChannel }}
          senderName={sender?.name ?? ''}
          environment={sender?.environment}
          recipientName={recipientName}
          files={files}
          canSend={canSend}
          onClose={() => setPreviewOpen(false)}
          onSend={() => {
            setPreviewOpen(false);
            void submit();
          }}
        />
      )}
    </form>
  );
}
