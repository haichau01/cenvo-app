import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { OrderStage, ShopOrder } from '@/lib/api/types'

/** Stages after which nothing changes any more: stop asking the server. */
const FINAL_STAGES: OrderStage[] = ['Collected', 'Rejected', 'Cancelled']
/** The customer's page checks for news this often while the order is in progress. */
const POLL_MS = 10_000

const orderKey = (branchId: string, token: string) => ['shop', 'order', branchId, token] as const

export function useOrder(branchId: string, token: string) {
  return useQuery({
    queryKey: orderKey(branchId, token),
    queryFn: () => shopFetch<ShopOrder>(`/branches/${branchId}/orders/${token}`),
    refetchInterval: (query) => (query.state.data && FINAL_STAGES.includes(query.state.data.stage) ? false : POLL_MS),
    refetchOnWindowFocus: true,
  })
}

export function useCancelOrder(branchId: string, token: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => shopFetch<void>(`/branches/${branchId}/orders/${token}/cancel`, { method: 'POST' }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: orderKey(branchId, token) }),
  })
}
