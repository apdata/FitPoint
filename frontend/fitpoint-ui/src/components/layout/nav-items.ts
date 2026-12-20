import {
  Database,
  FileText,
  Inbox,
  LayoutDashboard,
  Send,
  Settings,
  type LucideIcon,
} from 'lucide-react';

export interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
}

export const navItems: NavItem[] = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/inbox', label: 'Inbox', icon: Inbox },
  { to: '/compose', label: 'Versand', icon: Send },
  { to: '/delivery-points', label: 'Zustellpunkte', icon: Database },
  { to: '/message-types', label: 'Fachnachrichten', icon: FileText },
  { to: '/settings', label: 'Einstellungen', icon: Settings },
];
