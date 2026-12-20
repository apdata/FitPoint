import { NavLink } from 'react-router';
import { cn } from '@/lib/utils';

const tabs = [
  { to: '/message-types', label: 'Fachnachrichten', end: true },
  { to: '/message-types/types', label: 'Nachrichtentypen', end: false },
  { to: '/message-types/catalogs', label: 'Schemas und Kataloge', end: false },
];

export function MessageTypesTabs() {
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
