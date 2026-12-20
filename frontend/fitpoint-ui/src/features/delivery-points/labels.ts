import type { StatusTone } from '@/components/common/status-badge';
import type { DeliveryPointType, FitConnectEnvironment } from '@/types/api';

export const environmentLabels: Record<FitConnectEnvironment, string> = {
  Test: 'Test',
  Stage: 'Stage',
  Prod: 'Produktion',
};

export const deliveryPointTypeLabels: Record<DeliveryPointType, string> = {
  Administration: 'Verwaltung (Typ A)',
  OnlineService: 'Onlinedienst (Typ C)',
};

const statusLabels: Record<string, { label: string; tone: StatusTone }> = {
  Active: { label: 'Aktiv', tone: 'success' },
  Inactive: { label: 'Inaktiv', tone: 'neutral' },
  Created: { label: 'Angelegt', tone: 'warning' },
  Draft: { label: 'Entwurf', tone: 'warning' },
  Decommissioned: { label: 'Stillgelegt', tone: 'danger' },
};

export function destinationStatus(status: string): { label: string; tone: StatusTone } {
  return statusLabels[status] ?? { label: status, tone: 'neutral' };
}
