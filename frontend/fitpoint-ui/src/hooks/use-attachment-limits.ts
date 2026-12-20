import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/services/api';
import type { DestinationLimits, LimitSide, RequestLimitChange } from '@/types/api';

const limitsKey = (deliveryPointId: string) => ['attachment-limits', deliveryPointId] as const;
const guid = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

/** Grenzen für eine Sendung; erst abgefragt, wenn Absender und Empfänger feststehen. */
export function useApplicableLimits(senderId: string, recipientId: string) {
  return useQuery({
    queryKey: [...limitsKey(senderId), recipientId],
    queryFn: () => api.getApplicableLimits(senderId, recipientId),
    enabled: senderId !== '' && guid.test(recipientId),
    staleTime: 5 * 60_000,
  });
}

/** Grenzen eines eigenen Zustellpunkts, auf Knopfdruck geladen. */
export function useAttachmentLimits(deliveryPointId: string, enabled: boolean) {
  return useQuery({
    queryKey: limitsKey(deliveryPointId),
    queryFn: () => api.getAttachmentLimits(deliveryPointId),
    enabled,
  });
}

export function useRequestLimitChange(deliveryPointId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (body: RequestLimitChange) => api.requestLimitChange(deliveryPointId, body),
    onSuccess: (limits: DestinationLimits) =>
      queryClient.setQueryData(limitsKey(deliveryPointId), limits),
  });
}

export function useWithdrawLimitChange(deliveryPointId: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (side: LimitSide) => api.withdrawLimitChange(deliveryPointId, side),
    onSuccess: (limits: DestinationLimits) =>
      queryClient.setQueryData(limitsKey(deliveryPointId), limits),
  });
}
