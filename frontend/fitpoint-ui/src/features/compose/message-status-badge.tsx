import { StatusBadge, type StatusTone } from '@/components/common/status-badge';
import type { MessageStatus } from '@/types/api';

const labels: Record<MessageStatus, { label: string; tone: StatusTone }> = {
  Draft: { label: 'Entwurf', tone: 'neutral' },
  Pending: { label: 'Wartet', tone: 'neutral' },
  Sending: { label: 'Wird gesendet', tone: 'warning' },
  Submitted: { label: 'Übermittelt', tone: 'primary' },
  Delivered: { label: 'Angenommen', tone: 'success' },
  Rejected: { label: 'Abgelehnt', tone: 'danger' },
  Failed: { label: 'Fehlgeschlagen', tone: 'danger' },
  Received: { label: 'Angenommen', tone: 'success' },
  AwaitingAcknowledgement: { label: 'Zu bestätigen', tone: 'warning' },
};

export function MessageStatusBadge({ status }: { status: MessageStatus }) {
  const { label, tone } = labels[status];
  return <StatusBadge tone={tone}>{label}</StatusBadge>;
}
