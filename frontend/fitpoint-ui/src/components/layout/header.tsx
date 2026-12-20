import { CircleHelp, Moon, Settings, Sun } from 'lucide-react';
import { Link, useLocation } from 'react-router';
import { navItems } from '@/components/layout/nav-items';
import { useTheme } from '@/components/layout/theme-provider';
import { ConnectionBadge } from '@/components/common/connection-badge';
import { StatusBadge } from '@/components/common/status-badge';
import { Button, buttonVariants } from '@/components/ui/button';
import { useDeliveryPoints } from '@/hooks/use-delivery-points';
import { useSettings, useUpdateSettings } from '@/hooks/use-settings';
import { useSystemInfo } from '@/hooks/use-system-info';

interface HeaderProps {
  helpOpen: boolean;
  onToggleHelp: () => void;
}

export function Header({ helpOpen, onToggleHelp }: HeaderProps) {
  const { pathname } = useLocation();
  const title =
    navItems.find((n) => (n.to === '/' ? pathname === '/' : pathname.startsWith(n.to)))?.label ??
    'FitPoint';
  const { data: info } = useSystemInfo();
  const { data: deliveryPoints } = useDeliveryPoints('', false);
  const environments = [...new Set(deliveryPoints?.map((d) => d.environment))].sort();
  const { isDark, setTheme } = useTheme();
  const { data: settings } = useSettings();
  const updateSettings = useUpdateSettings();

  const toggleTheme = (): void => {
    const next = isDark ? 'light' : 'dark';
    setTheme(next);
    if (settings) updateSettings.mutate({ ...settings, theme: next });
  };

  return (
    <header className="flex h-16 shrink-0 items-center justify-between border-b bg-card px-6">
      <div className="flex items-center gap-3">
        <h1 className="text-xl font-semibold">{title}</h1>
        {info?.fitConnectMode === 'Mock' && <StatusBadge tone="warning">Mock-Modus</StatusBadge>}
        {info?.fitConnectMode === 'Production' &&
          environments.map((e) => <ConnectionBadge key={e} environment={e} />)}
      </div>
      <div className="flex items-center gap-2">
        <Button variant="ghost" size="icon" onClick={toggleTheme} aria-label="Theme umschalten">
          {isDark ? <Sun /> : <Moon />}
        </Button>
        <Button variant="outline" aria-expanded={helpOpen} onClick={onToggleHelp}>
          <CircleHelp />
          Hilfe
        </Button>
        <Link to="/settings" className={buttonVariants({ variant: 'outline' })}>
          <Settings />
          Einstellungen
        </Link>
      </div>
    </header>
  );
}
