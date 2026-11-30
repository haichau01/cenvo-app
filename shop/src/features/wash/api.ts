import { useQuery } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { ShopWashPriceList } from '@/lib/api/types'

/** Chain-wide price list (the same at every branch). */
export function useWashPriceList() {
  return useQuery({
    queryKey: ['shop', 'car-wash'],
    queryFn: () => shopFetch<ShopWashPriceList>('/car-wash'),
    staleTime: 10 * 60_000,
  })
}
