import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { OnlineOrder, RejectOnlineOrderInput } from '@/lib/api/types'
import { useRealtimeEvent } from '@/lib/realtime'

const inboxKey = ['online-orders', 'inbox'] as const

/** Inbox of the branch; refreshed whenever the server signals a change (new order, handled on another tablet). */
export function useOnlineInbox(enabled = true) {
  const queryClient = useQueryClient()
  useRealtimeEvent('onlineOrdersChanged', () => void queryClient.invalidateQueries({ queryKey: inboxKey }))
  return useQuery({
    queryKey: inboxKey,
    queryFn: () => apiFetch<OnlineOrder[]>('/api/online-orders'),
    staleTime: 30_000,
    enabled,
  })
}

function useInboxMutation<TVariables>(request: (variables: TVariables) => Promise<void>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => queryClient.invalidateQueries({ queryKey: inboxKey }),
    meta: { inlineError: true },
  })
}

export const useConfirmOnlineOrder = () =>
  useInboxMutation((id: string) => apiFetch<void>(`/api/online-orders/${id}/confirm`, { method: 'POST' }))

export const useRejectOnlineOrder = () =>
  useInboxMutation(({ id, input }: { id: string; input: RejectOnlineOrderInput }) =>
    apiFetch<void>(`/api/online-orders/${id}/reject`, { method: 'POST', body: input }))

export const useMarkRefunded = () =>
  useInboxMutation((id: string) => apiFetch<void>(`/api/online-orders/${id}/refunded`, { method: 'POST' }))
