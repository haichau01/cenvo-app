import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type {
  CompleteRepairInput, MaintenanceInput, RepairReportInput, WorkDetail, WorkKind, WorkListItem, WorkStatus,
} from '@/lib/api/types'
import { useEquipmentMutation } from './assets'
import { equipmentKeys } from './keys'

export interface WorkFilter {
  status?: WorkStatus
  kind?: WorkKind
  assetId?: string
}

export const useWorks = (filter: WorkFilter) => useQuery({
  queryKey: equipmentKeys.works(filter),
  queryFn: () => {
    const params = new URLSearchParams(Object.entries(filter).filter(([, value]) => value) as [string, string][])
    return apiFetch<WorkListItem[]>(`/api/equipment/works?${params}`)
  },
  placeholderData: keepPreviousData,
})

export const useWork = (id: string) =>
  useQuery({ queryKey: equipmentKeys.work(id), queryFn: () => apiFetch<WorkDetail>(`/api/equipment/works/${id}`) })

/** Any staff member: report a broken machine. Refreshes only the option list (staff cannot read the rest). */
export function useReportRepair() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: RepairReportInput) => apiFetch<string>('/api/equipment/repairs', { method: 'POST', body: input }),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: equipmentKeys.options }),
    meta: { inlineError: true },
  })
}

export const useAssignRepair = () => useEquipmentMutation(({ id, assigneeName }: { id: string; assigneeName: string }) =>
  apiFetch<void>(`/api/equipment/repairs/${id}/assign`, { method: 'POST', body: { assigneeName } }))

export const useCompleteRepair = () => useEquipmentMutation(({ id, input }: { id: string; input: CompleteRepairInput }) =>
  apiFetch<void>(`/api/equipment/repairs/${id}/complete`, { method: 'POST', body: input }))

export const useRecordMaintenance = () => useEquipmentMutation((input: MaintenanceInput) =>
  apiFetch<string>('/api/equipment/maintenance', { method: 'POST', body: input }))

export const useCancelWork = () => useEquipmentMutation(({ id, reason }: { id: string; reason: string }) =>
  apiFetch<void>(`/api/equipment/works/${id}/cancel`, { method: 'POST', body: { reason } }))
