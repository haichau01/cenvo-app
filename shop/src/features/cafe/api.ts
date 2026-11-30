import { useQuery } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { ShopMenuItem } from '@/lib/api/types'

export function useCafeMenu(branchId: string | undefined) {
  return useQuery({
    queryKey: ['shop', 'cafe-menu', branchId],
    queryFn: () => shopFetch<ShopMenuItem[]>(`/branches/${branchId}/cafe-menu`),
    enabled: branchId !== undefined,
    staleTime: 5 * 60_000,
  })
}
