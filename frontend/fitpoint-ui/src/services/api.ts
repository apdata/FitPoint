import { request } from '@/services/api-client';
import type {
  Backup,
  BackupOverview,
  Draft,
  DraftContent,
  CreatePortalDestination,
  DraftListItem,
  PortalDestination,
  UpdatePortalDestination,
  BusinessMessage,
  BusinessMessageListItem,
  MessageType,
  PayloadValidationResult,
  SaveBusinessMessage,
  SaveMessageType,
  ValidatePayload,
  BrowseMode,
  ConnectionTestResult,
  Credential,
  DeliveryPointDetails,
  ApplicableLimits,
  Area,
  CodeList,
  DestinationLimits,
  LoadCodeListsResult,
  LocalSchema,
  PayloadFormat,
  ReadablePayload,
  SaveLocalSchema,
  Finding,
  LimitSide,
  TransferEvent,
  RequestLimitChange,
  DeliveryPointFromKeySet,
  RecipientSearchResult,
  DeliveryPointListItem,
  DeliveryPointSyncResult,
  KeyPurpose,
  KeySet,
  MessageDirection,
  MessageDetails,
  MessageFilter,
  MessageListItem,
  QueuedSubmission,
  SaveCredential,
  SaveDeliveryPoint,
  SendMessage,
  SendReply,
  DestinationInfo,
  FitConnectMode,
  DashboardSummary,
  Settings,
  SetupStatus,
  SetupTestResult,
  SyncResult,
  SystemInfo,
} from '@/types/api';

/** Alle Aufrufe der lokalen API an einer Stelle. Komponenten nutzen sie in der Regel über die Hooks in `src/hooks`. */
export const api = {
  getSystemInfo: () => request<SystemInfo>('GET', '/system/info'),
  setFitConnectMode: (mode: FitConnectMode) =>
    request<SystemInfo>('PUT', '/system/fit-connect-mode', { mode }),
  getSetupStatus: () => request<SetupStatus>('GET', '/setup/status'),
  listRecentDatabases: () => request<string[]>('GET', '/setup/recent'),
  browseDatabase: (mode: BrowseMode) =>
    request<{ path: string | null }>('POST', '/setup/browse', { mode }),
  testDatabase: (path: string) => request<SetupTestResult>('POST', '/setup/test', { path }),
  createDatabase: (path: string) => request<SetupStatus>('POST', '/setup/create', { path }),
  openDatabase: (path: string, applyMigrations: boolean) =>
    request<SetupStatus>('POST', '/setup/open', { path, applyMigrations }),
  getSettings: () => request<Settings>('GET', '/settings'),
  updateSettings: (settings: Settings) => request<Settings>('PUT', '/settings', settings),
  getDashboardSummary: () => request<DashboardSummary>('GET', '/dashboard/summary'),

  listCredentials: () => request<Credential[]>('GET', '/credentials'),
  createCredential: (body: SaveCredential) => request<Credential>('POST', '/credentials', body),
  updateCredential: (id: string, body: SaveCredential) =>
    request<Credential>('PUT', `/credentials/${id}`, body),
  deleteCredential: (id: string) => request<void>('DELETE', `/credentials/${id}`),

  listSchemas: () => request<LocalSchema[]>('GET', '/catalogs/schemas'),
  saveSchema: (body: SaveLocalSchema) => request<LocalSchema>('PUT', '/catalogs/schemas', body),
  deleteSchema: (id: string) => request<void>('DELETE', `/catalogs/schemas/${id}`),
  loadCodeLists: (schemaId: string) =>
    request<LoadCodeListsResult>('POST', `/catalogs/schemas/${schemaId}/code-lists`),
  listCodeLists: () => request<CodeList[]>('GET', '/catalogs/code-lists'),
  importCodeList: (content: string) =>
    request<CodeList>('POST', '/catalogs/code-lists', { content }),
  deleteCodeList: (id: string) => request<void>('DELETE', `/catalogs/code-lists/${id}`),
  readPayload: (format: PayloadFormat, content: string, schemaUri: string | null) =>
    request<ReadablePayload>('POST', '/catalogs/readable', { format, content, schemaUri }),

  getAttachmentLimits: (deliveryPointId: string) =>
    request<DestinationLimits>('GET', `/delivery-points/${deliveryPointId}/attachment-limits`),
  getApplicableLimits: (deliveryPointId: string, destinationId: string) =>
    request<ApplicableLimits>(
      'GET',
      `/delivery-points/${deliveryPointId}/attachment-limits/to/${encodeURIComponent(destinationId)}`,
    ),
  requestLimitChange: (deliveryPointId: string, body: RequestLimitChange) =>
    request<DestinationLimits>(
      'POST',
      `/delivery-points/${deliveryPointId}/attachment-limits/change-request`,
      body,
    ),
  withdrawLimitChange: (deliveryPointId: string, side: LimitSide) =>
    request<DestinationLimits>(
      'DELETE',
      `/delivery-points/${deliveryPointId}/attachment-limits/change-request/${side}`,
    ),

  listPortalDestinations: (credentialId: string) =>
    request<PortalDestination[]>('GET', `/credentials/${credentialId}/destinations`),
  createPortalDestination: (credentialId: string, body: CreatePortalDestination) =>
    request<DeliveryPointDetails>('POST', `/credentials/${credentialId}/destinations`, body),
  updatePortalDestination: (
    credentialId: string,
    destinationId: string,
    body: UpdatePortalDestination,
  ) =>
    request<PortalDestination>(
      'PATCH',
      `/credentials/${credentialId}/destinations/${destinationId}`,
      body,
    ),
  uploadPortalKeys: (credentialId: string, destinationId: string, keySetId: string) =>
    request<void>('POST', `/credentials/${credentialId}/destinations/${destinationId}/keys`, {
      keySetId,
    }),

  listDeliveryPoints: (search: string, includeInactive: boolean) =>
    request<DeliveryPointListItem[]>(
      'GET',
      `/delivery-points?${new URLSearchParams({ search, includeInactive: String(includeInactive) }).toString()}`,
    ),
  getDeliveryPoint: (id: string) => request<DeliveryPointDetails>('GET', `/delivery-points/${id}`),
  createDeliveryPoint: (body: SaveDeliveryPoint) =>
    request<DeliveryPointDetails>('POST', '/delivery-points', body),
  updateDeliveryPoint: (id: string, body: SaveDeliveryPoint) =>
    request<DeliveryPointDetails>('PUT', `/delivery-points/${id}`, body),
  deleteDeliveryPoint: (id: string) => request<void>('DELETE', `/delivery-points/${id}`),
  addDeliveryPointKey: (id: string, purpose: KeyPurpose, jwk: string) =>
    request<DeliveryPointDetails>('POST', `/delivery-points/${id}/keys`, {
      purpose,
      jwk,
    }),
  removeDeliveryPointKey: (id: string, keyId: string) =>
    request<DeliveryPointDetails>('DELETE', `/delivery-points/${id}/keys/${keyId}`),
  listKeySets: () => request<KeySet[]>('GET', '/key-sets'),
  createKeySet: (body: { name: string; organization: string | null }) =>
    request<KeySet>('POST', '/key-sets', body),
  deleteKeySet: (id: string) => request<void>('DELETE', `/key-sets/${id}`),
  createDeliveryPointFromKeySet: (id: string, body: DeliveryPointFromKeySet) =>
    request<DeliveryPointDetails>('POST', `/key-sets/${id}/delivery-point`, body),
  assignKeySet: (id: string, deliveryPointId: string) =>
    request<DeliveryPointDetails>('PUT', `/key-sets/${id}/delivery-point/${deliveryPointId}`),
  testConnection: (id: string) =>
    request<ConnectionTestResult>('POST', `/delivery-points/${id}/connection-test`),
  syncDeliveryPoint: (id: string) =>
    request<DeliveryPointSyncResult>('POST', `/delivery-points/${id}/sync`),
  syncAll: () => request<SyncResult>('POST', '/sync'),

  listMessageTypes: () => request<MessageType[]>('GET', '/message-types'),
  createMessageType: (body: SaveMessageType) =>
    request<MessageType>('POST', '/message-types', body),
  updateMessageType: (id: string, body: SaveMessageType) =>
    request<MessageType>('PUT', `/message-types/${id}`, body),
  deleteMessageType: (id: string) => request<void>('DELETE', `/message-types/${id}`),
  loadMessageTypeSchema: (id: string) =>
    request<MessageType>('POST', `/message-types/${id}/schema`),

  listBusinessMessages: (messageTypeId: string, search: string) => {
    const query = new URLSearchParams();
    if (messageTypeId) query.set('messageTypeId', messageTypeId);
    if (search) query.set('search', search);
    return request<BusinessMessageListItem[]>('GET', `/business-messages?${query.toString()}`);
  },
  getBusinessMessage: (id: string) => request<BusinessMessage>('GET', `/business-messages/${id}`),
  getBusinessMessageOriginal: (id: string) =>
    request<string>('GET', `/business-messages/${id}/original`, undefined, 'text'),
  createBusinessMessage: (body: SaveBusinessMessage) =>
    request<BusinessMessage>('POST', '/business-messages', body),
  updateBusinessMessage: (id: string, body: SaveBusinessMessage) =>
    request<BusinessMessage>('PUT', `/business-messages/${id}`, body),
  deleteBusinessMessage: (id: string) => request<void>('DELETE', `/business-messages/${id}`),
  duplicateBusinessMessage: (id: string) =>
    request<BusinessMessage>('POST', `/business-messages/${id}/duplicate`),
  validatePayload: (body: ValidatePayload) =>
    request<PayloadValidationResult>('POST', '/validation', body),
  listQueue: (id: string) => request<QueuedSubmission[]>('GET', `/delivery-points/${id}/queue`),
  getQueuedHistory: (id: string, submissionId: string, caseId: string) =>
    request<TransferEvent[]>(
      'GET',
      `/delivery-points/${id}/queue/${submissionId}/history?caseId=${caseId}`,
    ),
  rejectQueued: (id: string, submissionId: string, findings: Finding[]) =>
    request<void>('POST', `/delivery-points/${id}/queue/${submissionId}/reject`, {
      findings,
      confirmed: true,
    }),

  listMessages: (direction: MessageDirection, limit = 100) =>
    request<MessageListItem[]>('GET', `/messages?direction=${direction}&limit=${String(limit)}`),
  findMessages: (filter: MessageFilter) => {
    const query = new URLSearchParams();
    if (filter.direction) query.set('direction', filter.direction);
    if (filter.deliveryPointId) query.set('deliveryPointId', filter.deliveryPointId);
    if (filter.search) query.set('search', filter.search);
    if (filter.unreadOnly) query.set('unreadOnly', 'true');
    if (filter.archived !== undefined) query.set('archived', String(filter.archived));
    if (filter.status) query.set('status', filter.status);
    if (filter.messageType) query.set('messageType', filter.messageType);
    if (filter.errorsOnly) query.set('errorsOnly', 'true');
    query.set('limit', String(filter.limit ?? 200));
    return request<MessageListItem[]>('GET', `/messages?${query.toString()}`);
  },
  getMessage: (id: string) => request<MessageDetails>('GET', `/messages/${id}`),
  updateMessageFlags: (id: string, flags: { isRead?: boolean; isArchived?: boolean }) =>
    request<MessageDetails>('PATCH', `/messages/${id}`, flags),
  listMessageServiceTypes: () => request<string[]>('GET', '/messages/message-types'),
  acceptMessage: (id: string, findings: Finding[]) =>
    request<MessageDetails>('POST', `/messages/${id}/accept`, { findings }),
  rejectMessage: (id: string, findings: Finding[], includeReport: boolean) =>
    request<MessageDetails>('POST', `/messages/${id}/reject`, {
      findings,
      includeReport,
      confirmed: true,
    }),
  getMessageHistory: (id: string) => request<TransferEvent[]>('GET', `/messages/${id}/history`),
  deleteMessage: (id: string) => request<void>('DELETE', `/messages/${id}`),
  getAttachment: (messageId: string, attachmentId: string) =>
    request<Blob>('GET', `/messages/${messageId}/attachments/${attachmentId}`, undefined, 'blob'),
  exportMessage: (id: string) => request<Blob>('GET', `/messages/${id}/export`, undefined, 'blob'),
  listDrafts: () => request<DraftListItem[]>('GET', '/drafts'),
  getDraft: (id: string) => request<Draft>('GET', `/drafts/${id}`),
  saveDraft: (id: string | null, body: DraftContent) =>
    id === null
      ? request<DraftListItem>('POST', '/drafts', body)
      : request<DraftListItem>('PUT', `/drafts/${id}`, body),
  deleteDraft: (id: string) => request<void>('DELETE', `/drafts/${id}`),
  listBackups: () => request<BackupOverview>('GET', '/backups'),
  createBackup: () => request<Backup>('POST', '/backups'),
  findAreas: (senderDeliveryPointId: string, search: string) =>
    request<Area[]>(
      'GET',
      `/outbox/areas?${new URLSearchParams({ senderDeliveryPointId, search }).toString()}`,
    ),
  findRecipients: (senderDeliveryPointId: string, serviceIdentifier: string, areaId: string) =>
    request<RecipientSearchResult>(
      'GET',
      `/outbox/recipients?${new URLSearchParams({ senderDeliveryPointId, serviceIdentifier, areaId }).toString()}`,
    ),
  getRecipient: (senderDeliveryPointId: string, destinationId: string) =>
    request<DestinationInfo>(
      'GET',
      `/outbox/recipients/${encodeURIComponent(destinationId)}?senderDeliveryPointId=${senderDeliveryPointId}`,
    ),
  sendMessage: (body: SendMessage) => request<MessageListItem>('POST', '/outbox', body),
  sendReply: (messageId: string, body: SendReply) =>
    request<MessageListItem>('POST', `/outbox/replies/${messageId}`, body),
  resendMessage: (id: string) => request<MessageListItem>('POST', `/outbox/${id}/resend`),
  refreshMessage: (id: string) => request<MessageListItem>('POST', `/outbox/${id}/refresh`),
};
