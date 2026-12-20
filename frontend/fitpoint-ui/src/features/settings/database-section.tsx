import { useState } from 'react';
import { useNavigate } from 'react-router';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { useSetupStatus } from '@/hooks/use-setup';

export function DatabaseSection() {
  const navigate = useNavigate();
  const { data } = useSetupStatus();
  const [confirmOpen, setConfirmOpen] = useState(false);

  return (
    <Card>
      <CardHeader>
        <CardTitle>Datenbank</CardTitle>
      </CardHeader>
      <CardContent className="flex flex-col gap-3">
        <div>
          <p className="text-sm text-muted-foreground">Aktueller Pfad</p>
          <p className="break-all font-mono text-sm">{data?.databasePath ?? '–'}</p>
        </div>
        <div>
          <Button variant="outline" onClick={() => setConfirmOpen(true)}>
            Datenbank wechseln
          </Button>
        </div>
      </CardContent>
      <ConfirmDialog
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        title="Datenbank wechseln?"
        description="Sie werden zum Einrichtungsassistenten weitergeleitet, um eine andere Datenbank zu erstellen oder zu öffnen."
        confirmLabel="Weiter"
        onConfirm={() => void navigate('/setup')}
      />
    </Card>
  );
}
