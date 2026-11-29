import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type {
  AssetDetail, AssetInput, AssetListItem, AssetOption, DueMaintenance, PlanInput, ProductDto, UsageInput, WashOffering,
} from '@/lib/api/types'
import { equipmentKeys } from './keys'

const TEN_MINUTES = 10 * 60 * 1000

export const useAssets = (includeRetired: boolean) => useQuery({
  queryKey: equipmentKeys.assets(includeRetired),
  queryFn: () => apiFetch<AssetListItem[]>(`/api/equipment/assets?includeRetired=${includeRetired}`),
})

export const useAsset = (id: string) =>
  useQuery({ queryKey: equipmentKeys.asset(id), queryFn: () => apiFetch<AssetDetail>(`/api/equipment/assets/${id}`) })

/** Machines any staff member can report a fault on. */
export const useAssetOptions = () =>
  useQuery({ queryKey: equipmentKeys.options, queryFn: () => apiFetch<AssetOption[]>('/api/equipment/assets/options') })

export const useDueMaintenance = () =>
  useQuery({ queryKey: equipmentKeys.due, queryFn: () => apiFetch<DueMaintenance[]>('/api/equipment/maintenance/due') })

/** Wash services a machine can be linked to. */
export const useWashOfferings = () => useQuery({
  queryKey: equipmentKeys.offerings,
  queryFn: () => apiFetch<WashOffering[]>('/api/carwash/services'),
  staleTime: TEN_MINUTES,
})

/** Products that can be taken from stock as spare parts. */
export const usePartProducts = () => useQuery({
  queryKey: equipmentKeys.parts,
  queryFn: async () => (await apiFetch<ProductDto[]>('/api/catalog/products')).filter((p) => p.trackStock),
  staleTime: TEN_MINUTES,
})

/** Every equipment write may change lists, the detail and due dates → refresh the whole module. */
export function useEquipmentMutation<TVariables, TResult>(request: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => void queryClient.invalidateQueries({ queryKey: equipmentKeys.all }),
    meta: { inlineError: true },
  })
}

export const useSaveAsset = () => useEquipmentMutation(({ id, input }: { id?: string; input: AssetInput }) =>
  id
    ? apiFetch<void>(`/api/equipment/assets/${id}`, { method: 'PUT', body: input }).then(() => id)
    : apiFetch<string>('/api/equipment/assets', { method: 'POST', body: input }))

export const useRetireAsset = () => useEquipmentMutation(({ id, retiredOn, reason }: { id: string; retiredOn: string; reason: string }) =>
  apiFetch<void>(`/api/equipment/assets/${id}/retire`, { method: 'POST', body: { retiredOn, reason } }))

export const useRunReading = () => useEquipmentMutation(({ id, runHours, note }: { id: string; runHours: number; note: string }) =>
  apiFetch<void>(`/api/equipment/assets/${id}/run-reading`, { method: 'POST', body: { runHours, note } }))

export const useSetUsages = () => useEquipmentMutation(({ id, usages }: { id: string; usages: UsageInput[] }) =>
  apiFetch<void>(`/api/equipment/assets/${id}/usages`, { method: 'PUT', body: usages }))

export const useSavePlan = () =>
  useEquipmentMutation(({ assetId, planId, input }: { assetId: string; planId?: string; input: PlanInput }) =>
    planId
      ? apiFetch<void>(`/api/equipment/plans/${planId}`, { method: 'PUT', body: input }).then(() => planId)
      : apiFetch<string>(`/api/equipment/assets/${assetId}/plans`, { method: 'POST', body: input }))
