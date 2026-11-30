import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { ShopCategory, ShopProduct, ShopProductDetail } from '@/lib/api/types'

const FIVE_MINUTES = 5 * 60_000

export function useProducts(branchId: string | undefined, categoryId: string | null, search: string) {
  const params = new URLSearchParams()
  if (categoryId) params.set('categoryId', categoryId)
  if (search) params.set('q', search)
  return useQuery({
    queryKey: ['shop', 'products', branchId, categoryId, search],
    queryFn: () => shopFetch<ShopProduct[]>(`/branches/${branchId}/products?${params}`),
    enabled: branchId !== undefined,
    staleTime: FIVE_MINUTES,
    placeholderData: keepPreviousData, // keep the grid while the next search loads
  })
}

export function useProduct(branchId: string | undefined, id: string) {
  return useQuery({
    queryKey: ['shop', 'product', branchId, id],
    queryFn: () => shopFetch<ShopProductDetail>(`/branches/${branchId}/products/${id}`),
    enabled: branchId !== undefined,
    staleTime: FIVE_MINUTES,
  })
}

export function useProductCategories(branchId: string | undefined) {
  return useQuery({
    queryKey: ['shop', 'product-categories', branchId],
    queryFn: () => shopFetch<ShopCategory[]>(`/branches/${branchId}/product-categories`),
    enabled: branchId !== undefined,
    staleTime: FIVE_MINUTES,
  })
}
