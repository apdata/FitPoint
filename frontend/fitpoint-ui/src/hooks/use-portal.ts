import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { CreatePortalDestination, UpdatePortalDestination } from '@/types/api';

const portalKey = (credentialId: string) => ['portal-destinations', credentialId] as const;

/** Zustellpunkte bei FIT-Connect; erst nach Auswahl der Zugangsdaten abgefragt. */
export function usePortalDestinations(credentialId: string) {
  return useQuery({
    queryKey: portalKey(credentialId),
    queryFn: () => api.listPortalDestinations(credentialId),
    enabled: credentialId !== '',
  });
}

export function useUpdatePortalDestination(credentialId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (v: { destinationId: string; body: UpdatePortalDestination }) =>
      api.updatePortalDestination(credentialId, v.destinationId, v.body),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: portalKey(credentialId) }),
  });
}

/** Legt den Zustellpunkt bei FIT-Connect und in FitPoint an; der Schlüsselsatz geht an ihn über. */
export function useCreatePortalDestination(credentialId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: CreatePortalDestination) => api.createPortalDestination(credentialId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: portalKey(credentialId) });
      void queryClient.invalidateQueries({ queryKey: ['delivery-points'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
      void queryClient.invalidateQueries({ queryKey: ['key-sets'], refetchType: 'none' });
    },
  });
}

export function useUploadPortalKeys() {
  return useMutation({
    mutationFn: (v: { credentialId: string; destinationId: string; keySetId: string }) =>
      api.uploadPortalKeys(v.credentialId, v.destinationId, v.keySetId),
  });
}
