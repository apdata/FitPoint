import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { useTheme } from '@/components/layout/theme-provider';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Label } from '@/components/ui/label';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { Switch } from '@/components/ui/switch';
import { Field } from '@/components/common/field';
import { useUpdateSettings } from '@/hooks/use-settings';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { LogLevel, Settings, Theme } from '@/types/api';

/** Allgemeine Einstellungen. Die Darstellung wechselt sofort, alles andere gilt erst nach dem Speichern. */
export function SettingsForm({ settings }: { settings: Settings }) {
  const [form, setForm] = useState(settings);
  const { setTheme } = useTheme();
  const update = useUpdateSettings();
  const errors = update.error;

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    update.mutate(form);
  };

  return (
    <form onSubmit={onSubmit}>
      <Card>
        <CardHeader>
          <CardTitle>Allgemein</CardTitle>
        </CardHeader>
        <CardContent className="flex flex-col gap-5">
          <Field label="Darstellung" htmlFor="theme" errors={fieldErrors(errors, 'theme')}>
            <Select
              id="theme"
              value={form.theme}
              onChange={(e) => {
                const theme = e.target.value as Theme; // Optionen sind auf Theme begrenzt
                setForm({ ...form, theme });
                setTheme(theme);
              }}
            >
              <option value="system">System</option>
              <option value="light">Hell</option>
              <option value="dark">Dunkel</option>
            </Select>
          </Field>

          <div className="flex items-center justify-between">
            <Label htmlFor="autoSync">Automatische Synchronisierung</Label>
            <Switch
              id="autoSync"
              checked={form.autoSyncEnabled}
              onCheckedChange={(autoSyncEnabled) => setForm({ ...form, autoSyncEnabled })}
            />
          </div>

          <Field
            label="Synchronisierungsintervall (Minuten)"
            htmlFor="interval"
            errors={fieldErrors(errors, 'syncIntervalMinutes')}
          >
            <Input
              id="interval"
              type="number"
              min={1}
              value={form.syncIntervalMinutes}
              onChange={(e) =>
                setForm({
                  ...form,
                  syncIntervalMinutes: Number(e.target.value),
                })
              }
            />
          </Field>

          <div className="flex items-center justify-between">
            <Label htmlFor="notifications">Windows-Hinweis bei neuen Nachrichten</Label>
            <Switch
              id="notifications"
              checked={form.notificationsEnabled}
              onCheckedChange={(notificationsEnabled) => setForm({ ...form, notificationsEnabled })}
            />
          </div>

          <div className="flex items-center justify-between">
            <Label htmlFor="tray">Beim Schließen im Infobereich weiterlaufen</Label>
            <Switch
              id="tray"
              checked={form.keepRunningInTray}
              onCheckedChange={(keepRunningInTray) => setForm({ ...form, keepRunningInTray })}
            />
          </div>

          <Field label="Log-Level" htmlFor="logLevel" errors={fieldErrors(errors, 'logLevel')}>
            <Select
              id="logLevel"
              value={form.logLevel}
              onChange={(e) => setForm({ ...form, logLevel: e.target.value as LogLevel })} // Optionen begrenzt
            >
              <option value="Debug">Debug</option>
              <option value="Information">Information</option>
              <option value="Warning">Warnung</option>
              <option value="Error">Fehler</option>
            </Select>
          </Field>

          <Field
            label="Exportverzeichnis"
            htmlFor="exportDirectory"
            errors={fieldErrors(errors, 'exportDirectory')}
          >
            <Input
              id="exportDirectory"
              value={form.exportDirectory ?? ''}
              onChange={(e) => setForm({ ...form, exportDirectory: e.target.value || null })}
            />
          </Field>

          <div className="flex items-center justify-between">
            <Label htmlFor="autoBackup">Datenbank täglich sichern</Label>
            <Switch
              id="autoBackup"
              checked={form.autoBackupEnabled}
              onCheckedChange={(autoBackupEnabled) => setForm({ ...form, autoBackupEnabled })}
            />
          </div>

          <Field
            label="Sicherungsverzeichnis"
            htmlFor="backupDirectory"
            errors={fieldErrors(errors, 'backupDirectory')}
          >
            <Input
              id="backupDirectory"
              placeholder="Ordner „Sicherungen“ neben der Datenbank"
              value={form.backupDirectory ?? ''}
              onChange={(e) => setForm({ ...form, backupDirectory: e.target.value || null })}
            />
          </Field>

          {errors && !(errors instanceof ApiError && errors.errors) && (
            <ErrorDisplay error={errors} />
          )}
          <div className="flex items-center gap-3">
            <Button type="submit" disabled={update.isPending}>
              Speichern
            </Button>
            {update.isSuccess && <span className="text-sm text-success">Gespeichert</span>}
          </div>
        </CardContent>
      </Card>
    </form>
  );
}
