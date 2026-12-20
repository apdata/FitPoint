import { Navigate, Outlet } from 'react-router';
import { LoadingOverlay } from '@/components/common/loading-overlay';
import { ErrorDisplay } from '@/components/common/error-display';
import { Header } from '@/components/layout/header';
import { Sidebar } from '@/components/layout/sidebar';
import { StatusBar } from '@/components/layout/status-bar';
import { HelpPanel } from '@/features/help/help-panel';
import { useLocalStorageFlag } from '@/hooks/use-local-storage-flag';
import { useSetupStatus } from '@/hooks/use-setup';

export function AppLayout() {
  const [collapsed, setCollapsed] = useLocalStorageFlag('fitpoint.sidebar-collapsed');
  const [helpOpen, setHelpOpen] = useLocalStorageFlag('fitpoint.help-open');
  const { data: setup, error, isPending } = useSetupStatus();

  if (isPending) return <LoadingOverlay />;
  if (error)
    return (
      <div className="p-6">
        <ErrorDisplay error={error} />
      </div>
    );
  if (!setup.isConfigured) return <Navigate to="/setup" replace />;

  return (
    <div className="flex h-screen min-w-[900px]">
      <Sidebar collapsed={collapsed} onToggle={() => setCollapsed(!collapsed)} />
      <div className="flex min-w-0 flex-1 flex-col">
        <Header helpOpen={helpOpen} onToggleHelp={() => setHelpOpen(!helpOpen)} />
        <div className="flex min-h-0 flex-1">
          <main className="relative min-w-0 flex-1 overflow-y-auto p-6">
            <Outlet />
          </main>
          {helpOpen && <HelpPanel onClose={() => setHelpOpen(false)} />}
        </div>
        <StatusBar />
      </div>
    </div>
  );
}
