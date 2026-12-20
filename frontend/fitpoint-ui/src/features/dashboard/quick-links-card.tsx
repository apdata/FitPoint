import { Inbox, Send } from 'lucide-react';
import { Link } from 'react-router';
import { buttonVariants } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';

export function QuickLinksCard() {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Schnelleinstieg</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-wrap gap-3">
        <Link to="/inbox" className={buttonVariants({ variant: 'outline' })}>
          <Inbox /> Zur Inbox
        </Link>
        <Link to="/compose" className={buttonVariants()}>
          <Send /> Nachricht versenden
        </Link>
      </CardContent>
    </Card>
  );
}
