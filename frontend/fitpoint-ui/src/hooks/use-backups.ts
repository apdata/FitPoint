import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';

const queryKey = ['backups'] as const;

export function useBackups() {
  return useQuery({ queryKey, queryFn: api.listBackups });
}

export function useCreateBackup() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: api.createBackup,
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  });
}
