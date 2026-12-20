import { ChevronRight, CircleHelp, Database, FolderOpen, FilePlus2 } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';
import { ConfirmDialog } from '@/components/common/confirm-dialog';
import { ErrorDisplay } from '@/components/common/error-display';
import { Logo } from '@/components/common/logo';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { HelpPanel } from '@/features/help/help-panel';
import { useLocalStorageFlag } from '@/hooks/use-local-storage-flag';
import {
  useBrowseDatabase,
  useCreateDatabase,
  useOpenDatabase,
  useRecentDatabases,
  useTestDatabase,
} from '@/hooks/use-setup';
import { useSystemInfo } from '@/hooks/use-system-info';
import { SetupTestResultView } from '@/features/setup/setup-test-result';
import { ApiError } from '@/services/api-client';
import type { BrowseMode } from '@/types/api';

/** Startbildschirm: Datenbank auswählen oder anlegen. Ohne geöffnete Datenbank ist nur diese Seite erreichbar. */
export function SetupPage() {
  const navigate = useNavigate();
  const [helpOpen, setHelpOpen] = useLocalStorageFlag('fitpoint.help-open');
  const [mode, setMode] = useState<BrowseMode | null>(null);
  const [path, setPath] = useState<string | null>(null);
  const [migrationPath, setMigrationPath] = useState<string | null>(null);
  const recent = useRecentDatabases();
  const { data: info } = useSystemInfo();
  const hasRecent = (recent.data?.length ?? 0) > 0;

  const browse = useBrowseDatabase();
  const test = useTestDatabase();
  const create = useCreateDatabase();
  const open = useOpenDatabase();

  const chooseMode = (next: BrowseMode): void => {
    browse.mutate(next, {
      onSuccess: (result) => {
        if (!result.path) return;
        setMode(next);
        setPath(result.path);
        test.reset();
        create.reset();
        open.reset();
      },
    });
  };

  const goToDashboard = (): void => void navigate('/', { replace: true });

  const openDatabase = (target: string, applyMigrations: boolean): void => {
    browse.reset();
    test.reset();
    create.reset();
    open.mutate(
      { path: target, applyMigrations },
      {
        onSuccess: goToDashboard,
        onError: (error) => {
          if (error instanceof ApiError && error.hasType('migrations-pending')) {
            setMigrationPath(target);
          }
        },
      },
    );
  };

  const finish = (): void => {
    if (!path) return;
    if (mode === 'create') create.mutate(path, { onSuccess: goToDashboard });
    else openDatabase(path, false);
  };

  const actionError = create.error ?? browse.error ?? test.error ?? open.error;
  // Eine ausstehende Aktualisierung ist kein Fehler; danach fragt der Dialog unten.
  const showActionError = !(
    open.error instanceof ApiError && open.error.hasType('migrations-pending')
  );

  return (
    <div className="flex h-screen">
      <div className="min-w-0 flex-1 overflow-y-auto">
        <div className="mx-auto flex max-w-3xl flex-col gap-6 p-8">
          <Logo variant="wordmark" className="my-4 h-24 self-center text-logo" />
          <div className="flex items-center gap-3">
            <div>
              <h1 className="text-2xl font-semibold">
                {hasRecent ? 'Datenbank auswählen' : 'FitPoint einrichten'}
              </h1>
              <p className="text-muted-foreground">
                Wählen Sie die Datenbank, mit der FitPoint arbeitet.
              </p>
            </div>
            <Button
              variant="outline"
              className="ml-auto"
              aria-expanded={helpOpen}
              onClick={() => setHelpOpen(!helpOpen)}
            >
              <CircleHelp />
              Hilfe
            </Button>
          </div>

          {recent.error && <ErrorDisplay error={recent.error} />}
          {hasRecent && (
            <Card>
              <CardHeader>
                <CardTitle>Zuletzt geöffnet</CardTitle>
                <CardDescription>Ein Klick öffnet die Datenbank.</CardDescription>
              </CardHeader>
              <CardContent>
                <ul className="divide-y overflow-hidden rounded-md border">
                  {recent.data?.map((p) => (
                    <li key={p}>
                      <button
                        type="button"
                        disabled={open.isPending}
                        onClick={() => openDatabase(p, false)}
                        className="flex w-full items-center gap-3 px-3 py-3 text-left hover:bg-muted focus-visible:bg-muted focus-visible:outline-none disabled:opacity-60"
                      >
                        <Database className="size-4 shrink-0 text-primary" />
                        <span className="min-w-0 flex-1">
                          <span className="block font-medium">{p.split(/[\\/]/).at(-1)}</span>
                          <span className="block break-all text-xs text-muted-foreground">{p}</span>
                        </span>
                        <ChevronRight className="size-4 shrink-0 text-muted-foreground" />
                      </button>
                    </li>
                  ))}
                </ul>
              </CardContent>
            </Card>
          )}

          <div className="grid gap-4 sm:grid-cols-2">
            <Card>
              <CardHeader>
                <CardTitle>Neue Datenbank erstellen</CardTitle>
                <CardDescription>Legt eine neue, leere FitPoint-Datenbank an.</CardDescription>
              </CardHeader>
              <CardContent>
                <Button onClick={() => chooseMode('create')} disabled={browse.isPending}>
                  <FilePlus2 /> Speicherort wählen
                </Button>
              </CardContent>
            </Card>
            <Card>
              <CardHeader>
                <CardTitle>Bestehende Datenbank öffnen</CardTitle>
                <CardDescription>Verwendet eine vorhandene FitPoint-Datenbank.</CardDescription>
              </CardHeader>
              <CardContent>
                <Button
                  variant="outline"
                  onClick={() => chooseMode('open')}
                  disabled={browse.isPending}
                >
                  <FolderOpen /> Datei wählen
                </Button>
              </CardContent>
            </Card>
          </div>

          {path && mode && (
            <Card>
              <CardHeader>
                <CardTitle>Ausgewählter Pfad</CardTitle>
                <CardDescription className="break-all">{path}</CardDescription>
              </CardHeader>
              <CardContent className="flex flex-col gap-4">
                {test.data && <SetupTestResultView result={test.data} />}
                <div className="flex gap-3">
                  <Button
                    variant="outline"
                    onClick={() => test.mutate(path)}
                    disabled={test.isPending}
                  >
                    Verbindung testen
                  </Button>
                  <Button onClick={finish} disabled={create.isPending || open.isPending}>
                    {mode === 'create' ? 'Datenbank erstellen' : 'Datenbank öffnen'}
                  </Button>
                </div>
              </CardContent>
            </Card>
          )}

          {actionError && showActionError && <ErrorDisplay error={actionError} />}

          <ConfirmDialog
            open={migrationPath !== null}
            onOpenChange={(isOpen) => !isOpen && setMigrationPath(null)}
            title="Datenbank aktualisieren?"
            description="Die Datenbank wird aktualisiert. Eine vorherige Sicherung wird empfohlen."
            confirmLabel="Jetzt aktualisieren"
            onConfirm={() => migrationPath && openDatabase(migrationPath, true)}
          />

          {info && (
            <footer className="flex flex-col items-center gap-1 text-center text-xs text-muted-foreground">
              <p className="font-medium">FitPoint {info.version}</p>
              <p>{info.fitConnectPackages.map((p) => `${p.name} ${p.version}`).join(' · ')}</p>
            </footer>
          )}
        </div>
      </div>
      {helpOpen && <HelpPanel onClose={() => setHelpOpen(false)} />}
    </div>
  );
}
