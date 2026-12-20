import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { SendMessage, SendReply } from '@/types/api';

export const outgoingMessagesQueryKey = ['messages', 'Outgoing'] as const;

export function useOutgoingMessages() {
  return useQuery({
    queryKey: outgoingMessagesQueryKey,
    queryFn: () => api.listMessages('Outgoing'),
  });
}

/** Empfänger prüfen: liest Leistungen und Schemas der Ziel-Destination. */
export function useRecipientLookup() {
  return useMutation({
    mutationFn: (v: { senderId: string; destinationId: string }) =>
      api.getRecipient(v.senderId, v.destinationId),
  });
}

export function useAreaSearch() {
  return useMutation({
    mutationFn: (v: { senderId: string; search: string }) => api.findAreas(v.senderId, v.search),
  });
}

export function useRecipientSearch() {
  return useMutation({
    mutationFn: (v: { senderId: string; serviceIdentifier: string; areaId: string }) =>
      api.findRecipients(v.senderId, v.serviceIdentifier, v.areaId),
  });
}

function useRefreshOutbox() {
  const queryClient = useQueryClient();
  return () => {
    void queryClient.invalidateQueries({ queryKey: ['messages'] });
    void queryClient.invalidateQueries({ queryKey: ['message'] });
    void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
  };
}

export function useSendMessage() {
  const refresh = useRefreshOutbox();
  return useMutation({
    mutationFn: (body: SendMessage) => api.sendMessage(body),
    onSuccess: refresh,
  });
}

/** Antwort auf eine angenommene Einreichung. */
export function useSendReply(messageId: string) {
  const refresh = useRefreshOutbox();
  return useMutation({
    mutationFn: (body: SendReply) => api.sendReply(messageId, body),
    onSuccess: refresh,
  });
}

/** Fehlgeschlagene Nachricht noch einmal übertragen. */
export function useResendMessage() {
  const refresh = useRefreshOutbox();
  return useMutation({ mutationFn: (id: string) => api.resendMessage(id), onSuccess: refresh });
}

export function useRefreshMessageStatus() {
  const refresh = useRefreshOutbox();
  return useMutation({ mutationFn: (id: string) => api.refreshMessage(id), onSuccess: refresh });
}
