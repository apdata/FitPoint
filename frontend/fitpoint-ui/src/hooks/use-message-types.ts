import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { SaveMessageType } from '@/types/api';

export const messageTypesQueryKey = ['message-types'] as const;

export function useMessageTypes() {
  return useQuery({ queryKey: messageTypesQueryKey, queryFn: api.listMessageTypes });
}

function useRefresh() {
  const queryClient = useQueryClient();
  return () => {
    void queryClient.invalidateQueries({ queryKey: messageTypesQueryKey });
    void queryClient.invalidateQueries({ queryKey: ['business-messages'] });
  };
}

export function useSaveMessageType() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string | null; body: SaveMessageType }) =>
      v.id ? api.updateMessageType(v.id, v.body) : api.createMessageType(v.body),
    onSuccess: refresh,
  });
}

export function useDeleteMessageType() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => api.deleteMessageType(id), onSuccess: refresh });
}

export function useLoadMessageTypeSchema() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (id: string) => api.loadMessageTypeSchema(id),
    onSuccess: refresh,
  });
}
