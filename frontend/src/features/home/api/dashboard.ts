import { useQuery } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { DashboardDto } from '@/lib/api/types'

/** Today's numbers move all day: refresh every minute while the home screen is open. */
export const useDashboard = () => useQuery({
  queryKey: ['reports', 'dashboard'],
  queryFn: () => apiFetch<DashboardDto>('/api/reports/dashboard'),
  refetchInterval: 60_000,
})
