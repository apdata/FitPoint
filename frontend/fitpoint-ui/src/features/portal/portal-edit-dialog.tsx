import { useState, type SyntheticEvent } from 'react';
import { ErrorDisplay } from '@/components/common/error-display';
import { Field } from '@/components/common/field';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { destinationStatus } from '@/features/delivery-points/labels';
import { ContactFields, emptyContact } from '@/features/portal/contact-fields';
import { useUpdatePortalDestination } from '@/hooks/use-portal';
import { ApiError, fieldErrors } from '@/services/api-client';
import type { PortalDestination, UpdatePortalDestination } from '@/types/api';

interface PortalEditDialogProps {
  credentialId: string;
  item: PortalDestination;
  onClose: () => void;
}

/** Name, Status und Ansprechpartner bei FIT-Connect ändern. Übertragen wird nur, was sich geändert hat. */
export function PortalEditDialog({ credentialId, item, onClose }: PortalEditDialogProps) {
  const { destination } = item;
  const original = destination.contact ?? emptyContact;
  const [name, setName] = useState(destination.name ?? '');
  const [status, setStatus] = useState(destination.status);
  const [contact, setContact] = useState(original);
  const update = useUpdatePortalDestination(credentialId);
  const err = update.error;

  const changes: UpdatePortalDestination = {};
  if (name !== (destination.name ?? '')) changes.name = name;
  if (status !== destination.status) changes.status = status;
  if (contact !== original) changes.contact = contact;

  // Stilllegen ist endgültig und geht nur im Portal.
  const statuses = [
    destination.status,
    ...item.nextStatuses.filter((s) => s !== 'Decommissioned' && s !== destination.status),
  ];

  const onSubmit = (e: SyntheticEvent): void => {
    e.preventDefault();
    update.mutate(
      { destinationId: destination.destinationId, body: changes },
      { onSuccess: onClose },
    );
  };

  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-w-2xl">
        <DialogTitle>Zustellpunkt bei FIT-Connect bearbeiten</DialogTitle>
        <DialogDescription>
          Leistungen, Schemas und Antwortkanäle ändern Sie im Self-Service-Portal.
        </DialogDescription>
        <form onSubmit={onSubmit} className="mt-4 grid gap-4 md:grid-cols-2">
          <Field label="Name" htmlFor="pe-name" errors={fieldErrors(err, 'name')}>
            <Input id="pe-name" value={name} onChange={(e) => setName(e.target.value)} autoFocus />
          </Field>
          <Field label="Status" htmlFor="pe-status" errors={fieldErrors(err, 'status')}>
            <Select id="pe-status" value={status} onChange={(e) => setStatus(e.target.value)}>
              {statuses.map((s) => (
                <option key={s} value={s}>
                  {destinationStatus(s).label}
                </option>
              ))}
            </Select>
          </Field>
          <ContactFields value={contact} error={err} onChange={setContact} />
          {err && !(err instanceof ApiError && err.errors) && (
            <div className="md:col-span-2">
              <ErrorDisplay error={err} />
            </div>
          )}
          <div className="flex justify-end gap-2 md:col-span-2">
            <Button type="button" variant="outline" onClick={onClose}>
              Abbrechen
            </Button>
            <Button type="submit" disabled={update.isPending || Object.keys(changes).length === 0}>
              {update.isPending ? 'Ändere …' : 'Bei FIT-Connect ändern'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
