import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { credentialsQueryKey } from '@/hooks/use-credentials';
import { api } from '@/services/api';
import type { DeliveryPointDetails, KeyPurpose, SaveDeliveryPoint } from '@/types/api';

const listKey = ['delivery-points'] as const;
const detailsKey = (id: string) => ['delivery-point', id] as const;

export function useDeliveryPoints(search: string, includeInactive: boolean) {
  return useQuery({
    queryKey: [...listKey, search, includeInactive],
    queryFn: () => api.listDeliveryPoints(search, includeInactive),
  });
}

export function useDeliveryPoint(id: string | undefined) {
  return useQuery({
    queryKey: detailsKey(id ?? ''),
    queryFn: () => api.getDeliveryPoint(id ?? ''),
    enabled: id !== undefined,
  });
}

/** Aktualisiert Details, Liste, Zugangsdaten-Zähler und Dashboard nach einer Änderung. */
function useRefresh() {
  const queryClient = useQueryClient();
  return (details?: DeliveryPointDetails) => {
    if (details) queryClient.setQueryData(detailsKey(details.id), details);
    void queryClient.invalidateQueries({ queryKey: listKey });
    void queryClient.invalidateQueries({ queryKey: credentialsQueryKey });
    void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
  };
}

export function useSaveDeliveryPoint() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { id: string | null; body: SaveDeliveryPoint }) =>
      v.id ? api.updateDeliveryPoint(v.id, v.body) : api.createDeliveryPoint(v.body),
    onSuccess: refresh,
  });
}

export function useDeleteDeliveryPoint() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (id: string) => api.deleteDeliveryPoint(id),
    onSuccess: () => refresh(),
  });
}

export function useAddDeliveryPointKey(id: string) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (v: { purpose: KeyPurpose; jwk: string }) =>
      api.addDeliveryPointKey(id, v.purpose, v.jwk),
    onSuccess: refresh,
  });
}

export function useRemoveDeliveryPointKey(id: string) {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (keyId: string) => api.removeDeliveryPointKey(id, keyId),
    onSuccess: refresh,
  });
}

/** Verbindungstest; das Ergebnis wird nicht zwischengespeichert, sondern direkt angezeigt. */
export function useTestConnection(id: string) {
  return useMutation({ mutationFn: () => api.testConnection(id) });
}

/** Aktualisiert nach einem Abruf Listen, Details, Dashboard und Systemmeldungen. */
function useRefreshAfterSync() {
  const queryClient = useQueryClient();
  return () => {
    void queryClient.invalidateQueries({ queryKey: listKey });
    void queryClient.invalidateQueries({ queryKey: ['delivery-point'] });
    void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    void queryClient.invalidateQueries({ queryKey: ['messages'] });
  };
}

export function useSyncDeliveryPoint(id: string) {
  const refresh = useRefreshAfterSync();
  return useMutation({ mutationFn: () => api.syncDeliveryPoint(id), onSuccess: refresh });
}

export function useSyncAll() {
  const refresh = useRefreshAfterSync();
  return useMutation({ mutationFn: api.syncAll, onSuccess: refresh });
}
