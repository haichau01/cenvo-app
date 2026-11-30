import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type {
  CustomerGroup, InvoiceDetail, InvoiceInput, InvoiceStatus, InvoiceSummary, RetailCustomer, RetailCustomerInput, ReturnInput,
  SaleProduct, SerialDto,
} from '@/lib/api/types'
import { retailKeys } from './keys'

const FIVE_MINUTES = 5 * 60 * 1000

/** Whole merchandise price list for a customer group (an appliance shop has a few hundred items at most). */
export const useSaleProducts = (groupId: string | null) => useQuery({
  queryKey: retailKeys.products(groupId),
  queryFn: () => apiFetch<SaleProduct[]>(`/api/retail/products${groupId ? `?groupId=${groupId}` : ''}`),
  staleTime: FIVE_MINUTES,
  placeholderData: keepPreviousData,
})

/** Units of one product still in the branch's stock — the serials a seller can pick. */
export const useInStockSerials = (productId: string) => useQuery({
  queryKey: retailKeys.serials(productId),
  queryFn: () => apiFetch<SerialDto[]>(`/api/inventory/serials?productId=${productId}&status=InStock`),
})

export const useGroups = () =>
  useQuery({ queryKey: retailKeys.groups, queryFn: () => apiFetch<CustomerGroup[]>('/api/retail/groups'), staleTime: FIVE_MINUTES })

export const useCustomers = (q: string, owingOnly = false) => useQuery({
  queryKey: retailKeys.customers(q, owingOnly),
  queryFn: () => apiFetch<RetailCustomer[]>(`/api/retail/customers?${new URLSearchParams({ q, owingOnly: String(owingOnly) })}`),
  placeholderData: keepPreviousData,
})

export const useCustomer = (id: string | null) => useQuery({
  queryKey: retailKeys.customer(id ?? ''),
  queryFn: () => apiFetch<RetailCustomer>(`/api/retail/customers/${id}`),
  enabled: id !== null,
})

export interface InvoiceFilter {
  from?: string
  to?: string
  q?: string
  status?: InvoiceStatus
  owingOnly?: boolean
}

export const useInvoices = (filter: InvoiceFilter) => useQuery({
  queryKey: retailKeys.invoices(filter),
  queryFn: () => {
    const entries = Object.entries(filter).filter(([, value]) => value !== undefined && value !== '' && value !== false)
    return apiFetch<InvoiceSummary[]>(`/api/retail/invoices?${new URLSearchParams(entries.map(([k, v]) => [k, String(v)]))}`)
  },
  placeholderData: keepPreviousData,
})

export const useInvoice = (id: string) =>
  useQuery({ queryKey: retailKeys.invoice(id), queryFn: () => apiFetch<InvoiceDetail>(`/api/retail/invoices/${id}`) })

/** Every retail write may change stock, debt and the money book → refresh the whole module. */
export function useRetailMutation<TVariables, TResult>(request: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => void queryClient.invalidateQueries({ queryKey: retailKeys.all }),
    meta: { inlineError: true },
  })
}

export const useCreateInvoice = () =>
  useRetailMutation((input: InvoiceInput) => apiFetch<string>('/api/retail/invoices', { method: 'POST', body: input }))

export const useCancelInvoice = () => useRetailMutation(({ id, reason }: { id: string; reason: string }) =>
  apiFetch<void>(`/api/retail/invoices/${id}/cancel`, { method: 'POST', body: { reason } }))

export const useCreateReturn = () =>
  useRetailMutation((input: ReturnInput) => apiFetch<string>('/api/retail/returns', { method: 'POST', body: input }))

export const useCancelReturn = () => useRetailMutation(({ id, reason }: { id: string; reason: string }) =>
  apiFetch<void>(`/api/retail/returns/${id}/cancel`, { method: 'POST', body: { reason } }))

export const useSaveCustomer = () => useRetailMutation(({ id, input }: { id?: string; input: RetailCustomerInput }) =>
  id
    ? apiFetch<void>(`/api/retail/customers/${id}`, { method: 'PUT', body: input }).then(() => id)
    : apiFetch<string>('/api/retail/customers', { method: 'POST', body: input }))
