import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { SaveCredential } from '@/types/api';

export const credentialsQueryKey = ['credentials'] as const;

export function useCredentials() {
  return useQuery({
    queryKey: credentialsQueryKey,
    queryFn: api.listCredentials,
  });
}

export function useSaveCredential() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (v: { id: string | null; body: SaveCredential }) =>
      v.id ? api.updateCredential(v.id, v.body) : api.createCredential(v.body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: credentialsQueryKey }),
  });
}

export function useDeleteCredential() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.deleteCredential(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: credentialsQueryKey }),
  });
}
