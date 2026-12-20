import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { Finding } from '@/types/api';

const queueKey = (id: string) => ['delivery-point-queue', id] as const;

/** Warteschlange bei FIT-Connect; wird erst auf Wunsch geladen, weil jeder Aufruf FIT-Connect anfragt. */
export function useQueue(id: string, enabled: boolean) {
  return useQuery({
    queryKey: queueKey(id),
    queryFn: () => api.listQueue(id),
    enabled,
    staleTime: Infinity,
  });
}

/** Protokoll einer wartenden Einreichung; bei jedem Öffnen frisch von FIT-Connect. */
export function useQueuedHistory(id: string, submissionId: string, caseId: string) {
  return useQuery({
    queryKey: [...queueKey(id), submissionId, 'history'],
    queryFn: () => api.getQueuedHistory(id, submissionId, caseId),
    gcTime: 0,
  });
}

export function useRejectQueued(id: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ submissionId, findings }: { submissionId: string; findings: Finding[] }) =>
      api.rejectQueued(id, submissionId, findings),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queueKey(id) });
      void queryClient.invalidateQueries({ queryKey: ['messages'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] });
    },
  });
}
