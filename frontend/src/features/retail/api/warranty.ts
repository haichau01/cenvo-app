import { useQuery } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { WarrantyClaim, WarrantyLookup, WarrantyStatus } from '@/lib/api/types'
import { retailKeys } from './keys'
import { useRetailMutation } from './sales'

/** Sold lines found by serial, phone or invoice code. */
export const useWarrantyLookup = (q: string) => useQuery({
  queryKey: retailKeys.warrantyLookup(q),
  queryFn: () => apiFetch<WarrantyLookup[]>(`/api/retail/warranty/lookup?q=${encodeURIComponent(q)}`),
  enabled: q.trim().length >= 3,
})

/** Empty status = claims still open (received or ready). */
export const useClaims = (status: WarrantyStatus | '') => useQuery({
  queryKey: retailKeys.claims(status),
  queryFn: () => apiFetch<WarrantyClaim[]>(`/api/retail/warranty/claims${status ? `?status=${status}` : ''}`),
})

export const useReceiveClaim = () =>
  useRetailMutation((input: { invoiceLineId: string; serialNo: string | null; problem: string }) =>
    apiFetch<string>('/api/retail/warranty/claims', { method: 'POST', body: input }))

export const useClaimReady = () => useRetailMutation(({ id, resolution }: { id: string; resolution: string }) =>
  apiFetch<void>(`/api/retail/warranty/claims/${id}/ready`, { method: 'POST', body: { resolution } }))

export const useClaimReturned = () =>
  useRetailMutation((id: string) => apiFetch<void>(`/api/retail/warranty/claims/${id}/returned`, { method: 'POST' }))

export const useCancelClaim = () => useRetailMutation(({ id, reason }: { id: string; reason: string }) =>
  apiFetch<void>(`/api/retail/warranty/claims/${id}/cancel`, { method: 'POST', body: { reason } }))
