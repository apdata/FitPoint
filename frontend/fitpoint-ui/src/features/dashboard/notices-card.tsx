import { Link } from 'react-router';
import { StatusBadge, type StatusTone } from '@/components/common/status-badge';
import { buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { formatDateTime } from '@/lib/format';
import type { SystemNotice } from '@/types/api';

const tones: Record<SystemNotice['severity'], StatusTone> = {
  Info: 'primary',
  Warning: 'warning',
  Error: 'danger',
};

export function NoticesCard({ notices }: { notices: SystemNotice[] }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Systemmeldungen</CardTitle>
      </CardHeader>
      <CardContent>
        <ul className="divide-y">
          {notices.map((n) => (
            <li key={n.id} className="flex items-center gap-3 py-2.5">
              <StatusBadge tone={tones[n.severity]}>{n.severity}</StatusBadge>
              <span className="flex-1">{n.text}</span>
              {n.renewKeysFor && (
                <Link
                  to={`/delivery-points/wizard?fuer=${n.renewKeysFor}`}
                  className={buttonVariants({ variant: 'outline', size: 'sm' })}
                >
                  Schlüssel erneuern
                </Link>
              )}
              <span className="text-xs text-muted-foreground">{formatDateTime(n.createdAt)}</span>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  );
}
