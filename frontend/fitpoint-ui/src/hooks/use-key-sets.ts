import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { DeliveryPointFromKeySet, KeySet } from '@/types/api';

const queryKey = ['key-sets'] as const;

export function useKeySets() {
  return useQuery({ queryKey, queryFn: api.listKeySets });
}

export function useCreateKeySet() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: api.createKeySet,
    onSuccess: (created) =>
      queryClient.setQueryData<KeySet[]>(queryKey, (current) => [created, ...(current ?? [])]),
  });
}

export function useDeleteKeySet() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.deleteKeySet(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  });
}

/** Schlüsselwechsel: Ein bestehender Zustellpunkt übernimmt den Schlüsselsatz. */
export function useAssignKeySet(keySetId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (deliveryPointId: string) => api.assignKeySet(keySetId, deliveryPointId),
    onSuccess: (saved) => {
      queryClient.setQueryData(['delivery-point', saved.id], saved);
      void queryClient.invalidateQueries({ queryKey: ['delivery-points'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      void queryClient.invalidateQueries({ queryKey, refetchType: 'none' });
    },
  });
}

/** Legt den Zustellpunkt an; der Schlüsselsatz geht dabei an ihn über. */
export function useCreateDeliveryPointFromKeySet(keySetId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: DeliveryPointFromKeySet) =>
      api.createDeliveryPointFromKeySet(keySetId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['delivery-points'] });
      void queryClient.invalidateQueries({ queryKey: ['credentials'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      // Die Schlüsselsatz-Liste erst beim nächsten Öffnen neu laden; der letzte Schritt zeigt noch das Ergebnis.
      void queryClient.invalidateQueries({ queryKey, refetchType: 'none' });
    },
  });
}
