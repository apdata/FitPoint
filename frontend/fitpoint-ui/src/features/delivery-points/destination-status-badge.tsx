import { StatusBadge } from '@/components/common/status-badge';
import { destinationStatus } from '@/features/delivery-points/labels';

/** Status eines Zustellpunkts bei FIT-Connect. */
export function DestinationStatusBadge({ status }: { status: string }) {
  const { label, tone } = destinationStatus(status);
  return <StatusBadge tone={tone}>{label}</StatusBadge>;
}
