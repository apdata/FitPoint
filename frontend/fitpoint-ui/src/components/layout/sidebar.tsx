import { ChevronsLeft, ChevronsRight } from 'lucide-react';
import { NavLink } from 'react-router';
import { Logo } from '@/components/common/logo';
import { navItems } from '@/components/layout/nav-items';
import { Tooltip } from '@/components/ui/tooltip';
import { cn } from '@/lib/utils';

interface SidebarProps {
  collapsed: boolean;
  onToggle: () => void;
}

export function Sidebar({ collapsed, onToggle }: SidebarProps) {
  return (
    <aside
      className={cn(
        'flex shrink-0 flex-col bg-sidebar text-sidebar-foreground transition-[width] duration-200',
        collapsed ? 'w-16' : 'w-60',
      )}
    >
      <div className="flex h-16 items-center gap-3 border-b border-sidebar-border px-4">
        <Logo variant="symbol" className="size-8 shrink-0 text-white" />
        {!collapsed && <span className="text-lg font-semibold text-white">FitPoint</span>}
      </div>

      <nav className="flex flex-1 flex-col gap-1 p-3">
        {navItems.map(({ to, label, icon: Icon }) => {
          const link = (
            <NavLink
              to={to}
              end={to === '/'}
              aria-label={label}
              className={({ isActive }) =>
                cn(
                  'flex h-10 items-center gap-3 rounded-md border-l-2 px-3 text-sm font-medium transition-colors hover:bg-sidebar-active/60',
                  isActive ? 'border-primary bg-sidebar-active text-white' : 'border-transparent',
                )
              }
            >
              <Icon className="size-5 shrink-0" />
              {!collapsed && <span>{label}</span>}
            </NavLink>
          );
          return collapsed ? (
            // Das div nimmt die Tooltip-Props auf; am NavLink würde Radix die className-Funktion zu Text machen.
            <Tooltip key={to} content={label}>
              <div>{link}</div>
            </Tooltip>
          ) : (
            <div key={to}>{link}</div>
          );
        })}
      </nav>

      <button
        type="button"
        onClick={onToggle}
        aria-label={collapsed ? 'Seitenleiste ausklappen' : 'Seitenleiste einklappen'}
        className="flex h-12 items-center justify-center gap-2 border-t border-sidebar-border text-sm hover:bg-sidebar-active/60"
      >
        {collapsed ? <ChevronsRight className="size-5" /> : <ChevronsLeft className="size-5" />}
        {!collapsed && <span>Einklappen</span>}
      </button>
    </aside>
  );
}
