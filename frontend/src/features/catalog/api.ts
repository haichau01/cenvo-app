import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { OnlineListingInput, ProductDto, ProductImage } from '@/lib/api/types'
import { shrinkPhoto } from '@/lib/photo'

/** Products a customer can buy online: café menu items or appliances. */
export type OnlineKind = 'FinishedGood' | 'Merchandise'

/** Longest side of a product image — a phone shows it at most ~400px wide, so 1000px stays sharp at 2×. */
const PRODUCT_IMAGE_SIDE = 1000

const productsKey = (kind: OnlineKind) => ['catalog', 'products', kind] as const

export const useOnlineProducts = (kind: OnlineKind) => useQuery({
  queryKey: productsKey(kind),
  queryFn: () => apiFetch<ProductDto[]>(`/api/catalog/products?kind=${kind}`),
  staleTime: 60_000,
})

function useProductMutation<TVariables, TResult>(request: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['catalog', 'products'] }),
    meta: { inlineError: true },
  })
}

export const useSetOnlineListing = () =>
  useProductMutation(({ id, input }: { id: string; input: OnlineListingInput }) =>
    apiFetch<void>(`/api/catalog/products/${id}/online`, { method: 'PUT', body: input }))

export const useUploadProductImage = () =>
  useProductMutation(async ({ id, file }: { id: string; file: File }) => {
    const form = new FormData()
    form.append('file', await shrinkPhoto(file, PRODUCT_IMAGE_SIDE), 'anh.jpg')
    return apiFetch<ProductImage>(`/api/catalog/products/${id}/image`, { method: 'PUT', body: form })
  })

export const useRemoveProductImage = () =>
  useProductMutation((id: string) => apiFetch<void>(`/api/catalog/products/${id}/image`, { method: 'DELETE' }))
