import { StatusBadge, type StatusTone } from '@/components/common/status-badge';
import { useSystemInfo } from '@/hooks/use-system-info';
import type { FitConnectEnvironment } from '@/types/api';

const environments: Record<FitConnectEnvironment, { label: string; tone: StatusTone }> = {
  Test: { label: 'FIT-Connect TEST', tone: 'primary' },
  Stage: { label: 'FIT-Connect STAGE', tone: 'warning' },
  Prod: { label: 'FIT-Connect PROD', tone: 'danger' },
};

/** Zeigt, wohin Nachrichten tatsächlich gehen: Simulation oder Umgebung der Zugangsdaten. */
export function ConnectionBadge({ environment }: { environment: FitConnectEnvironment }) {
  const { data: info } = useSystemInfo();
  if (!info) return null;
  if (info.fitConnectMode === 'Mock') return <StatusBadge tone="warning">Mock-Modus</StatusBadge>;
  const { label, tone } = environments[environment];
  return <StatusBadge tone={tone}>{label}</StatusBadge>;
}
