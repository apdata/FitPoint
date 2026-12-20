import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { DraftContent } from '@/types/api';

const queryKey = ['drafts'] as const;

export function useDrafts() {
  return useQuery({ queryKey, queryFn: api.listDrafts });
}

export function useSaveDraft() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (v: { id: string | null; content: DraftContent }) => api.saveDraft(v.id, v.content),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  });
}

/** Lädt einen Entwurf samt Anhängen zum Weiterbearbeiten. */
export function useOpenDraft() {
  return useMutation({ mutationFn: (id: string) => api.getDraft(id) });
}

export function useDeleteDraft() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => api.deleteDraft(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey }),
  });
}
