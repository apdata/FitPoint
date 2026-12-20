import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { BrowseMode } from '@/types/api';

export const setupStatusQueryKey = ['setup-status'] as const;

export function useSetupStatus() {
  return useQuery({ queryKey: setupStatusQueryKey, queryFn: api.getSetupStatus, retry: false });
}

/** Zuletzt geöffnete Datenbanken, neueste zuerst. */
export function useRecentDatabases() {
  return useQuery({ queryKey: ['recent-databases'], queryFn: api.listRecentDatabases });
}

export function useBrowseDatabase() {
  return useMutation({ mutationFn: (mode: BrowseMode) => api.browseDatabase(mode) });
}

export function useTestDatabase() {
  return useMutation({ mutationFn: (path: string) => api.testDatabase(path) });
}

export function useCreateDatabase() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (path: string) => api.createDatabase(path),
    // Status sofort setzen, damit das Layout nach der Navigation nicht zurück zum Setup leitet.
    onSuccess: (status) => {
      queryClient.setQueryData(setupStatusQueryKey, status);
      void queryClient.invalidateQueries();
    },
  });
}

export function useOpenDatabase() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (v: { path: string; applyMigrations: boolean }) =>
      api.openDatabase(v.path, v.applyMigrations),
    // Status sofort setzen, damit das Layout nach der Navigation nicht zurück zum Setup leitet.
    onSuccess: (status) => {
      queryClient.setQueryData(setupStatusQueryKey, status);
      void queryClient.invalidateQueries();
    },
  });
}
