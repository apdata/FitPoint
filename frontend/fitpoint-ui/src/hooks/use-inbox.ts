import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { MessageDetails, MessageFilter, Finding } from '@/types/api';

const messageKey = (id: string) => ['message', id] as const;

export function useMessages(filter: MessageFilter) {
  return useQuery({
    queryKey: ['messages', filter.direction, filter],
    queryFn: () => api.findMessages(filter),
    placeholderData: keepPreviousData,
  });
}

export function useMessage(id: string | undefined) {
  return useQuery({
    queryKey: messageKey(id ?? ''),
    queryFn: () => api.getMessage(id ?? ''),
    enabled: id !== undefined,
  });
}

/** Gelesen/Archiviert setzen; aktualisiert Details, Listen und den Ungelesen-Zähler im Dashboard. */
export function useUpdateMessageFlags(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (flags: { isRead?: boolean; isArchived?: boolean }) =>
      api.updateMessageFlags(id, flags),
    onSuccess: (details: MessageDetails) => {
      queryClient.setQueryData(messageKey(id), details);
      void queryClient.invalidateQueries({ queryKey: ['messages'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
  });
}

/** Alle Nachrichten eines Vorgangs (Einreichung und Antworten), älteste zuerst. */
export function useCaseMessages(caseId: string | null) {
  return useQuery({
    queryKey: ['messages', 'case', caseId],
    queryFn: () => api.findMessages({ search: caseId ?? '' }),
    enabled: caseId !== null,
    select: (messages) => [...messages].reverse(),
  });
}

export function useMessageServiceTypes() {
  return useQuery({
    queryKey: ['message-service-types'],
    queryFn: api.listMessageServiceTypes,
  });
}

function useAfterChange(id: string) {
  const queryClient = useQueryClient();
  return (details?: MessageDetails) => {
    if (details) queryClient.setQueryData(messageKey(id), details);
    void queryClient.invalidateQueries({ queryKey: ['messages'] });
    void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    void queryClient.invalidateQueries({ queryKey: ['delivery-point-queue'] });
    void queryClient.invalidateQueries({ queryKey: ['message-history', id] });
  };
}

/** Annahme bei FIT-Connect; die Einreichung verlässt die Warteschlange. */
export function useAcceptMessage(id: string) {
  const afterChange = useAfterChange(id);
  return useMutation({
    mutationFn: (findings: Finding[]) => api.acceptMessage(id, findings),
    onSuccess: afterChange,
  });
}

/** Verlauf bei FIT-Connect; erst auf Wunsch geladen, weil jeder Aufruf dort anfragt. */
export function useMessageHistory(id: string, enabled: boolean) {
  return useQuery({
    queryKey: ['message-history', id],
    queryFn: () => api.getMessageHistory(id),
    enabled,
    staleTime: Infinity,
  });
}

/** Endgültige Ablehnung, auf Wunsch samt den Befunden der Empfangsprüfung. */
export function useRejectMessage(id: string) {
  const afterChange = useAfterChange(id);
  return useMutation({
    mutationFn: (v: { findings: Finding[]; includeReport: boolean }) =>
      api.rejectMessage(id, v.findings, v.includeReport),
    onSuccess: afterChange,
  });
}

/** Löscht nur lokal. */
export function useDeleteMessage(id: string) {
  const queryClient = useQueryClient();
  const afterChange = useAfterChange(id);
  return useMutation({
    mutationFn: () => api.deleteMessage(id),
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: messageKey(id) });
      afterChange();
    },
  });
}
