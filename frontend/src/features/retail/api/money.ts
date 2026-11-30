import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type {
  CashbookDto, CashFund, GroupInput, GroupPriceInput, ManualEntryInput, Payable, Receivable, SaleProduct,
} from '@/lib/api/types'
import { retailKeys } from './keys'
import { useRetailMutation } from './sales'

export interface CashbookFilter {
  from: string
  to: string
  fund?: CashFund
}

export const useCashbook = (filter: CashbookFilter) => useQuery({
  queryKey: retailKeys.cashbook(filter),
  queryFn: () => {
    const params = new URLSearchParams({ from: filter.from, to: filter.to, ...(filter.fund ? { fund: filter.fund } : {}) })
    return apiFetch<CashbookDto>(`/api/retail/cashbook?${params}`)
  },
  placeholderData: keepPreviousData,
})

export const useReceivables = () =>
  useQuery({ queryKey: retailKeys.receivables, queryFn: () => apiFetch<Receivable[]>('/api/retail/receivables') })

export const usePayables = () =>
  useQuery({ queryKey: retailKeys.payables, queryFn: () => apiFetch<Payable[]>('/api/retail/payables') })

export const useGroupPrices = (groupId: string) => useQuery({
  queryKey: retailKeys.groupPrices(groupId),
  queryFn: () => apiFetch<SaleProduct[]>(`/api/retail/groups/${groupId}/prices`),
})

export const useCollect = () => useRetailMutation((input: { customerId: string; fund: CashFund; amount: number; note: string | null }) =>
  apiFetch<string>('/api/retail/collections', { method: 'POST', body: input }))

export const usePaySupplier = () => useRetailMutation((input: { supplierId: string; fund: CashFund; amount: number; note: string | null }) =>
  apiFetch<string>('/api/retail/supplier-payments', { method: 'POST', body: input }))

export const useAddEntry = () =>
  useRetailMutation((input: ManualEntryInput) => apiFetch<string>('/api/retail/cashbook', { method: 'POST', body: input }))

export const useCancelEntry = () => useRetailMutation(({ id, reason }: { id: string; reason: string }) =>
  apiFetch<void>(`/api/retail/cashbook/${id}/cancel`, { method: 'POST', body: { reason } }))

export const useSaveGroup = () => useRetailMutation(({ id, input }: { id?: string; input: GroupInput }) =>
  id
    ? apiFetch<void>(`/api/retail/groups/${id}`, { method: 'PUT', body: input }).then(() => id)
    : apiFetch<string>('/api/retail/groups', { method: 'POST', body: input }))

export const useDeleteGroup = () =>
  useRetailMutation((id: string) => apiFetch<void>(`/api/retail/groups/${id}`, { method: 'DELETE' }))

export const useSetGroupPrices = () => useRetailMutation(({ id, prices }: { id: string; prices: GroupPriceInput[] }) =>
  apiFetch<void>(`/api/retail/groups/${id}/prices`, { method: 'PUT', body: prices }))
