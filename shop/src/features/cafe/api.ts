import { useMutation, useQuery } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { CheckoutOptions, PlaceCafeOrderInput, PlacedOrder, ShopMenuItem } from '@/lib/api/types'

export function useCafeMenu(branchId: string | undefined) {
  return useQuery({
    queryKey: ['shop', 'cafe-menu', branchId],
    queryFn: () => shopFetch<ShopMenuItem[]>(`/branches/${branchId}/cafe-menu`),
    enabled: branchId !== undefined,
    staleTime: 5 * 60_000,
  })
}

/** Whether the shop takes VietQR transfers right now (the owner set a receiving account). */
export function useCheckoutOptions() {
  return useQuery({
    queryKey: ['shop', 'checkout-options'],
    queryFn: () => shopFetch<CheckoutOptions>('/checkout-options'),
    staleTime: 5 * 60_000,
  })
}

export function usePlaceCafeOrder(branchId: string | undefined) {
  return useMutation({
    mutationFn: (input: PlaceCafeOrderInput) =>
      shopFetch<PlacedOrder>(`/branches/${branchId}/cafe-orders`, { method: 'POST', body: input }),
  })
}
