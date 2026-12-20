export type FitConnectMode = 'Mock' | 'Production';

export interface SystemInfo {
  version: string;
  fitConnectMode: FitConnectMode;
  environment: string;
  fitConnectPackages: { name: string; version: string }[];
}

export interface SetupStatus {
  isConfigured: boolean;
  databasePath: string | null;
  databaseExists: boolean;
}

export type BrowseMode = 'create' | 'open';

export interface SetupTestResult {
  canConnect: boolean;
  fileExists: boolean;
  isFitPointDatabase: boolean;
  pendingMigrations: string[];
  message: string;
}

export type Theme = 'light' | 'dark' | 'system';
export type LogLevel = 'Debug' | 'Information' | 'Warning' | 'Error';

export interface Settings {
  theme: Theme;
  autoSyncEnabled: boolean;
  syncIntervalMinutes: number;
  logLevel: LogLevel;
  exportDirectory: string | null;
  autoBackupEnabled: boolean;
  /** null: Ordner „Sicherungen“ neben der Datenbank. */
  backupDirectory: string | null;
  /** Windows-Hinweis, wenn der automatische Abruf neue Nachrichten holt. */
  notificationsEnabled: boolean;
  /** Schließen des Fensters lässt FitPoint im Infobereich weiterlaufen. */
  keepRunningInTray: boolean;
}

export type ConnectionStatus = 'NotConfigured' | 'Connected' | 'Error';

export interface MessageSummary {
  id: string;
  deliveryPointName: string;
  subject: string | null;
  messageType: string | null;
  status: string;
  timestamp: string;
}

export interface SystemNotice {
  id: string;
  severity: 'Info' | 'Warning' | 'Error';
  text: string;
  createdAt: string;
  /** Zustellpunkt, dessen Schlüssel erneuert werden sollten. */
  renewKeysFor: string | null;
}

export interface DashboardSummary {
  unreadCount: number;
  receivedCount: number;
  sentCount: number;
  failedCount: number;
  awaitingAcknowledgementCount: number;
  deliveryPointCount: number;
  lastSyncAt: string | null;
  connection: {
    mode: FitConnectMode;
    status: ConnectionStatus;
    message: string | null;
  };
  recentIncoming: MessageSummary[];
  recentOutgoing: MessageSummary[];
  notices: SystemNotice[];
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

export type FitConnectEnvironment = 'Test' | 'Stage' | 'Prod';
export type DeliveryPointType = 'Administration' | 'OnlineService';
export type KeyPurpose = 'Decryption' | 'Signature';

export interface Credential {
  id: string;
  name: string;
  environment: FitConnectEnvironment;
  clientId: string;
  deliveryPointCount: number;
  createdAt: string;
}

/** clientSecret: beim Anlegen Pflicht, beim Ändern null = unverändert. */
export interface SaveCredential {
  name: string;
  environment: FitConnectEnvironment;
  clientId: string;
  clientSecret: string | null;
}

export interface DeliveryPointListItem {
  id: string;
  name: string;
  destinationId: string;
  type: DeliveryPointType;
  credentialName: string;
  environment: FitConnectEnvironment;
  isActive: boolean;
  lastSuccessfulSyncAt: string | null;
  lastSyncError: string | null;
  decryptionKeyCount: number;
  hasSignatureKey: boolean;
}

export interface KeyInfo {
  id: string;
  keyId: string;
  isPrimary: boolean;
  createdAt: string;
  /** Null, solange unbekannt. */
  certificateValidUntil: string | null;
}

export interface DeliveryPointDetails {
  id: string;
  name: string;
  destinationId: string;
  type: DeliveryPointType;
  credentialId: string;
  credentialName: string;
  environment: FitConnectEnvironment;
  isActive: boolean;
  lastSuccessfulSyncAt: string | null;
  lastSyncError: string | null;
  createdAt: string;
  decryptionKeys: KeyInfo[];
  signatureKey: KeyInfo | null;
}

export interface SaveDeliveryPoint {
  name: string;
  destinationId: string;
  type: DeliveryPointType;
  credentialId: string;
  isActive: boolean;
}

export interface PublicServiceInfo {
  identifier: string;
  regions: string[];
  submissionSchemas: SubmissionSchema[];
  replyChannels: string[];
  /** Schemas für Antworten über FIT-Connect. */
  replySchemas: SubmissionSchema[];
}

export interface ContactInfo {
  legalName: string | null;
  unit: string | null;
  address: string | null;
  phone: string | null;
  email: string | null;
}

/** Konfiguration des Zustellpunkts, wie FIT-Connect sie meldet. */
export interface DestinationInfo {
  destinationId: string;
  name: string | null;
  status: string;
  type: string;
  encryptionKeyId: string | null;
  metadataVersions: string[];
  services: PublicServiceInfo[];
  contact: ContactInfo | null;
  updatedAt: string | null;
}

export interface ConnectionTestResult {
  success: boolean;
  message: string;
  destination: DestinationInfo | null;
  testedAt: string;
}

export interface DeliveryPointSyncResult {
  deliveryPointId: string;
  name: string;
  success: boolean;
  received: number;
  awaitingAcknowledgement: number;
  pending: number;
  error: string | null;
}

export interface SyncResult {
  startedAt: string;
  deliveryPoints: DeliveryPointSyncResult[];
  outgoingStatusUpdates: number;
}

export type PayloadFormat = 'Json' | 'Xml';

/** Fachdatenschema; format ist null, wenn FIT-Connect keinen MIME-Typ nennt. */
export interface SubmissionSchema {
  uri: string;
  format: PayloadFormat | null;
}

export type MessageDirection = 'Incoming' | 'Outgoing';
export type MessageStatus =
  | 'Draft'
  | 'Pending'
  | 'Sending'
  | 'Submitted'
  | 'Delivered'
  | 'Rejected'
  | 'Failed'
  | 'Received'
  | 'AwaitingAcknowledgement';

export type MessageKind = 'Submission' | 'Reply';

export interface MessageListItem {
  id: string;
  direction: MessageDirection;
  kind: MessageKind;
  deliveryPointId: string;
  deliveryPointName: string;
  recipientDestinationId: string | null;
  submissionId: string | null;
  caseId: string | null;
  subject: string | null;
  messageType: string | null;
  format: PayloadFormat | null;
  status: MessageStatus;
  isRead: boolean;
  isArchived: boolean;
  lastError: string | null;
  createdAt: string;
  transferredAt: string | null;
  /** Ergebnis der Empfangsprüfung; null bei ausgehenden oder ohne Abruf abgelehnten Nachrichten. */
  isAcceptable: boolean | null;
  attachmentCount: number;
}

export interface SendMessage {
  senderDeliveryPointId: string;
  recipientDestinationId: string;
  serviceIdentifier: string;
  serviceName: string | null;
  region: string | null;
  format: PayloadFormat;
  dataSchemaUri: string;
  data: string;
  subject: string | null;
  attachments?: SendAttachment[];
  /** Nur Onlinedienste: Schema für Antworten; null = kein Rückkanal. */
  replySchemaUri: string | null;
  /** Antwortkanal außerhalb von FIT-Connect, statt `replySchemaUri`. */
  externalReplyChannel: ExternalReplyChannel | null;
  /** Frühere eigene Einreichung, in deren Vorgang diese geht; null = neuer Vorgang. */
  followUpToMessageId: string | null;
}

export interface SendReply {
  format: PayloadFormat;
  dataSchemaUri: string;
  data: string;
  subject: string | null;
  attachments: SendAttachment[];
}

/** content: Base64. */
export interface SendAttachment {
  fileName: string;
  mimeType: string | null;
  content: string;
}

export type ExternalReplyChannelType = 'Email' | 'DeMail' | 'Elster' | 'Fink' | 'IdBundDeMailbox';

/** Adresse, an die der Empfänger außerhalb von FIT-Connect antworten soll. */
export interface ExternalReplyChannel {
  type: ExternalReplyChannelType;
  address: string;
  /** Nur E-Mail. */
  pgpPublicKey: string | null;
  /** Nur ELSTER. */
  deliveryTicket: string | null;
  reference: string | null;
  /** Nur FINK. */
  host: string | null;
  /** Nur DeutschlandID. */
  useStatusMonitor: boolean;
}

export type FindingType =
  | 'TechnicalError'
  | 'DecryptionFailed'
  | 'DataDecryptionFailed'
  | 'DataMalformed'
  | 'DataSchemaViolation'
  | 'UnsupportedDataSchema'
  | 'UnsupportedService'
  | 'ServiceMismatch'
  | 'AttachmentDecryptionFailed'
  | 'AttachmentMissing'
  | 'AttachmentNotAllowed';

/** Technischer Befund für den Absender, bei Annahme oder Ablehnung. */
export interface Finding {
  type: FindingType;
  comment: string | null;
  attachmentId: string | null;
}

/** Ereignis aus dem Protokoll von FIT-Connect. */
export interface TransferEvent {
  type: 'Created' | 'Submitted' | 'Notified' | 'Forwarded' | 'Accepted' | 'Rejected' | 'Deleted';
  time: string;
  issuer: string | null;
  problems: string[];
}

export interface QueuedSubmission {
  submissionId: string;
  caseId: string;
  serviceIdentifier: string | null;
  serviceName: string | null;
  localMessageId: string | null;
  localError: string | null;
}

export interface MessageDetails extends MessageListItem {
  deliveryPointDestinationId: string;
  payload: string | null;
  dataSchemaUri: string | null;
  metadataJson: string | null;
  receiveReport: string | null;
  attachments: MessageAttachment[];
  replyToMessageId: string | null;
  /** Eingehend: Der Absender bietet einen Rückkanal über FIT-Connect an. */
  acceptsReply: boolean;
  replySchemas: SubmissionSchema[];
  /** Ausgehend: Der Schlüssel zum Entschlüsseln von Antworten ist gespeichert. */
  hasReplyKey: boolean;
  /** Vom Absender genannter Antwortkanal außerhalb von FIT-Connect. */
  externalReplyChannel: ExternalReplyChannel | null;
  serviceName: string | null;
  region: string | null;
}

export interface MessageAttachment {
  id: string;
  attachmentId: string;
  fileName: string | null;
  mimeType: string;
  description: string | null;
  purpose: string;
  size: number;
}

export interface MessageFilter {
  direction?: MessageDirection;
  deliveryPointId?: string;
  search?: string;
  unreadOnly?: boolean;
  archived?: boolean;
  limit?: number;
  status?: MessageStatus;
  messageType?: string;
  errorsOnly?: boolean;
}

export interface MessageType {
  id: string;
  name: string;
  serviceIdentifier: string;
  serviceName: string | null;
  format: PayloadFormat;
  schemaUri: string | null;
  hasSchema: boolean;
  schemaLoadedAt: string | null;
  description: string | null;
  businessMessageCount: number;
  createdAt: string;
}

export interface SaveMessageType {
  name: string;
  serviceIdentifier: string;
  serviceName: string | null;
  format: PayloadFormat;
  schemaUri: string | null;
  schemaContent: string | null;
  description: string | null;
}

export interface BusinessMessageListItem {
  id: string;
  name: string;
  messageTypeId: string | null;
  messageTypeName: string | null;
  format: PayloadFormat;
  originalFileName: string | null;
  updatedAt: string;
}

export interface BusinessMessage extends BusinessMessageListItem {
  content: string;
  hasOriginal: boolean;
  createdAt: string;
}

export interface SaveBusinessMessage {
  name: string;
  messageTypeId: string | null;
  format: PayloadFormat;
  content: string;
  originalFileName: string | null;
}

export interface ValidatePayload {
  format: PayloadFormat;
  content: string;
  messageTypeId: string | null;
  schemaUri: string | null;
}

export interface ValidationIssue {
  path: string;
  message: string;
}

export interface PayloadValidationResult {
  wellFormed: boolean;
  schemaChecked: boolean;
  isValid: boolean;
  schemaSource: string | null;
  hint: string | null;
  issues: ValidationIssue[];
}

/** Vom Assistenten erzeugte Schlüssel ohne Zustellpunkt; enthält nur öffentliche Teile. */
export interface KeySet {
  id: string;
  name: string;
  createdAt: string;
  certificatesValidUntil: string;
  encryption: PublicKey;
  signature: PublicKey;
}

export interface PublicKey {
  jwk: string;
  certificatePem: string;
}

export interface DeliveryPointFromKeySet {
  name: string;
  destinationId: string;
  credentialId: string;
}

/** Formularinhalt eines Entwurfs; alles darf unvollständig sein. */
export type DraftContent = Omit<SendMessage, 'attachments'> & { attachments: SendAttachment[] };

export interface DraftListItem {
  id: string;
  title: string;
  attachmentCount: number;
  updatedAt: string;
}

export interface Draft {
  id: string;
  content: DraftContent;
}

export interface Backup {
  fileName: string;
  createdAt: string;
  size: number;
  isAutomatic: boolean;
}

export interface BackupOverview {
  directory: string;
  backups: Backup[];
}

/** Gebiet aus dem Verzeichnis von FIT-Connect. */
export interface Area {
  id: string;
  name: string;
  type: string | null;
}

export interface RecipientMatch {
  destinationId: string;
  name: string;
  address: string | null;
}

export interface RecipientSearchResult {
  recipients: RecipientMatch[];
  /** Treffer mit ungültiger Signatur, an die nicht gesendet werden darf. */
  discarded: number;
}

/** Zustellpunkt bei FIT-Connect, den die Zugangsdaten verwalten dürfen. */
export interface PortalDestination {
  destination: DestinationInfo;
  nextStatuses: string[];
  /** Zugehöriger Zustellpunkt in FitPoint; null, wenn noch nicht übernommen. */
  deliveryPointId: string | null;
}

/** Nur gesetzte Felder werden geändert. */
export interface UpdatePortalDestination {
  name?: string;
  status?: string;
  contact?: ContactInfo;
  encryptionKeyId?: string;
}

export interface CreatePortalDestination {
  keySetId: string;
  name: string;
  contact: ContactInfo;
  serviceIdentifier: string;
  regions: string[];
  schemaUri: string;
  format: PayloadFormat;
  replySchemaUri: string | null;
}

export interface AttachmentLimit {
  maxCount: number;
  maxFileBytes: number;
  maxTotalBytes: number;
}

export type LimitSide = 'Receive' | 'Send';

export interface LimitChange {
  values: AttachmentLimit | null;
  status: 'Pending' | 'Withdrawn' | 'Accepted' | 'Rejected';
  reason: string | null;
  decisionComment: string | null;
  receivedAt: string;
}

export interface AttachmentLimitSide {
  current: AttachmentLimit | null;
  change: LimitChange | null;
}

/** Anhangsgrenzen eines eigenen Zustellpunkts. */
export interface DestinationLimits {
  platform: AttachmentLimit | null;
  receive: AttachmentLimitSide;
  send: AttachmentLimitSide;
}

/** Grenzen für eine Sendung an einen bestimmten Empfänger. */
export interface ApplicableLimits {
  limit: AttachmentLimit;
  /** False: Die Grenze des Empfängers war nicht abrufbar; er nimmt vielleicht weniger an. */
  recipientKnown: boolean;
}

export interface RequestLimitChange extends AttachmentLimit {
  side: LimitSide;
  reason: string;
  contactEmail: string | null;
}

export interface LocalSchema {
  id: string;
  schemaUri: string;
  name: string;
  format: PayloadFormat;
  /** Stored: bewusst hinterlegt, gilt auch im SDK; Cached: automatisch geladen. */
  origin: 'Stored' | 'Cached';
  loadedAt: string;
  codeListCount: number;
  missingCodeLists: string[];
}

export interface SaveLocalSchema {
  schemaUri: string | null;
  format: PayloadFormat;
  /** Null: von der Adresse laden. */
  content: string | null;
}

export interface CodeList {
  id: string;
  urn: string;
  version: string;
  name: string | null;
  entryCount: number;
  sourceUrl: string | null;
  loadedAt: string;
}

export interface LoadCodeListsResult {
  loaded: number;
  missing: string[];
}

/** Fachdaten mit Klartext, nur zur Anzeige. */
export interface ReadablePayload {
  schemaId: string | null;
  hint: string | null;
  nodes: ReadableNode[];
  missingCodeLists: string[];
}

export interface ReadableNode {
  key: string;
  label: string | null;
  value: string | null;
  valueLabel: string | null;
  children: ReadableNode[];
}
