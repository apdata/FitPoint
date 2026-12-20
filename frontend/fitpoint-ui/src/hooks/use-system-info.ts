import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { FitConnectMode } from '@/types/api';

const systemInfoQueryKey = ['system-info'] as const;

export function useSystemInfo() {
  return useQuery({ queryKey: systemInfoQueryKey, queryFn: api.getSystemInfo });
}

export function useSetFitConnectMode() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (mode: FitConnectMode) => api.setFitConnectMode(mode),
    onSuccess: (info) => {
      queryClient.setQueryData(systemInfoQueryKey, info);
      void queryClient.invalidateQueries();
    },
  });
}
