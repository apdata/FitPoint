import type { DeliveryPointSyncResult } from '@/types/api';

/** Kurztext zum Ergebnis eines Abrufs, z. B. „2 neu empfangen, 3 zu bestätigen“. */
export function describeSync(result: DeliveryPointSyncResult): string {
  const parts = [`${String(result.received)} neu empfangen`];
  if (result.awaitingAcknowledgement > 0)
    parts.push(`${String(result.awaitingAcknowledgement)} zu bestätigen`);
  if (result.pending > 0) parts.push(`${String(result.pending)} nicht abrufbar`);
  return parts.join(', ');
}
