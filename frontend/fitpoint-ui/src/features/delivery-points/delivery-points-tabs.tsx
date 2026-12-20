import { NavLink } from 'react-router';
import { cn } from '@/lib/utils';

const tabs = [
  { to: '/delivery-points', label: 'Zustellpunkte', end: true },
  { to: '/delivery-points/credentials', label: 'Zugangsdaten', end: false },
  { to: '/delivery-points/portal', label: 'Bei FIT-Connect', end: false },
];

export function DeliveryPointsTabs() {
  return (
    <nav className="flex gap-1 border-b">
      {tabs.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          end={tab.end}
          className={({ isActive }) =>
            cn(
              '-mb-px border-b-2 px-4 py-2 text-sm font-medium',
              isActive
                ? 'border-primary text-foreground'
                : 'border-transparent text-muted-foreground hover:text-foreground',
            )
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>
  );
}
