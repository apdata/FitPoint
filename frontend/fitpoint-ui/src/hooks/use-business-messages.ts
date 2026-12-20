import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { messageTypesQueryKey } from '@/hooks/use-message-types';
import { api } from '@/services/api';
import type { BusinessMessage, SaveBusinessMessage, ValidatePayload } from '@/types/api';

const listKey = ['business-messages'] as const;
const detailsKey = (id: string) => ['business-message', id] as const;

export function useBusinessMessages(messageTypeId: string, search: string) {
  return useQuery({
    queryKey: [...listKey, messageTypeId, search],
    queryFn: () => api.listBusinessMessages(messageTypeId, search),
    placeholderData: keepPreviousData,
  });
}

export function useBusinessMessage(id: string | undefined) {
  return useQuery({
    queryKey: detailsKey(id ?? ''),
    queryFn: () => api.getBusinessMessage(id ?? ''),
    enabled: id !== undefined,
  });
}

function useRefresh() {
  const queryClient = useQueryClient();
  return (saved?: BusinessMessage) => {
    if (saved) queryClient.setQueryData(detailsKey(saved.id), saved);
    void queryClient.invalidateQueries({ queryKey: listKey });
    void queryClient.invalidateQueries({ queryKey: messageTypesQueryKey });
  };
}

export function useSaveBusinessMessage() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string | null; body: SaveBusinessMessage }) =>
      v.id ? api.updateBusinessMessage(v.id, v.body) : api.createBusinessMessage(v.body),
    onSuccess: refresh,
  });
}

export function useDeleteBusinessMessage() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (id: string) => api.deleteBusinessMessage(id),
    onSuccess: () => refresh(),
  });
}

export function useDuplicateBusinessMessage() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (id: string) => api.duplicateBusinessMessage(id),
    onSuccess: refresh,
  });
}

export function useValidatePayload() {
  return useMutation({ mutationFn: (body: ValidatePayload) => api.validatePayload(body) });
}
