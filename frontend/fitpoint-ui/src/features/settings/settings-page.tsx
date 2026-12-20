import { ErrorDisplay } from '@/components/common/error-display';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { BackupSection } from '@/features/settings/backup-section';
import { DatabaseSection } from '@/features/settings/database-section';
import { ModeSection } from '@/features/settings/mode-section';
import { SettingsForm } from '@/features/settings/settings-form';
import { useSettings } from '@/hooks/use-settings';

export function SettingsPage() {
  const { data, error, isPending } = useSettings();

  if (isPending) return <LoadingOverlay />;
  if (error) return <ErrorDisplay error={error} />;

  return (
    <div className="flex max-w-3xl flex-col gap-6">
      <SettingsForm settings={data} />
      <ModeSection />
      <DatabaseSection />
      <BackupSection />
    </div>
  );
}
