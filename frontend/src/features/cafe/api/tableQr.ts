import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { TableQr } from '@/lib/api/types'

const tableQrKey = ['cafe', 'tables', 'qr'] as const

/** Every table with the secret of its QR (managers only). */
export function useTableQrCodes() {
  return useQuery({ queryKey: tableQrKey, queryFn: () => apiFetch<TableQr[]>('/api/cafe/tables/qr-codes') })
}

/** Issues a new QR for one table: the printed one stops working. */
export function useRotateTableQr() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (tableId: string) => apiFetch<TableQr>(`/api/cafe/tables/${tableId}/rotate-qr`, { method: 'POST' }),
    onSuccess: (rotated) =>
      queryClient.setQueryData<TableQr[]>(tableQrKey, (all) => all?.map((t) => (t.id === rotated.id ? rotated : t))),
  })
}
