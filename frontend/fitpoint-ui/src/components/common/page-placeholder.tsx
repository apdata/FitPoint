import { Construction } from 'lucide-react';
import { Card } from '@/components/ui/card';
import { EmptyState } from '@/components/common/empty-state';

export function PagePlaceholder() {
  return (
    <Card>
      <EmptyState
        icon={Construction}
        title="Dieses Modul wird im nächsten Schritt umgesetzt."
      />
    </Card>
  );
}
