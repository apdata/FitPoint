import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { PayloadFormat, SaveLocalSchema } from '@/types/api';

const schemasKey = ['catalog-schemas'] as const;
const codeListsKey = ['catalog-code-lists'] as const;
const readableKey = ['readable-payload'] as const;

export function useSchemas() {
  return useQuery({ queryKey: schemasKey, queryFn: api.listSchemas });
}

export function useCodeLists() {
  return useQuery({ queryKey: codeListsKey, queryFn: api.listCodeLists });
}

/** Beschriftete Fachdaten; ein unbekanntes Schema lädt FitPoint dabei von seiner Adresse. */
export function useReadablePayload(
  format: PayloadFormat,
  content: string,
  schemaUri: string | null,
  enabled: boolean,
) {
  return useQuery({
    queryKey: [...readableKey, format, schemaUri, content],
    queryFn: () => api.readPayload(format, content, schemaUri),
    enabled,
  });
}

function useRefresh() {
  const queryClient = useQueryClient();
  return () => {
    for (const queryKey of [schemasKey, codeListsKey, readableKey]) {
      void queryClient.invalidateQueries({ queryKey });
    }
  };
}

export function useSaveSchema() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (body: SaveLocalSchema) => api.saveSchema(body),
    onSuccess: refresh,
  });
}

export function useDeleteSchema() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => api.deleteSchema(id), onSuccess: refresh });
}

/** Lädt Codelisten aus dem FIM-Portal; auch bei einem Abbruch können einige gespeichert sein. */
export function useLoadCodeLists() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (schemaId: string) => api.loadCodeLists(schemaId),
    onSettled: refresh,
  });
}

export function useImportCodeList() {
  const refresh = useRefresh();
  return useMutation({
    mutationFn: (content: string) => api.importCodeList(content),
    onSuccess: refresh,
  });
}

export function useDeleteCodeList() {
  const refresh = useRefresh();
  return useMutation({ mutationFn: (id: string) => api.deleteCodeList(id), onSuccess: refresh });
}
