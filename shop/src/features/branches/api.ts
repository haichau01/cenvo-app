import { useQuery } from '@tanstack/react-query'
import { shopFetch } from '@/lib/api/client'
import type { ShopBranch } from '@/lib/api/types'
import { resolveBranchId, useSavedBranchId } from '@/lib/branch'

export function useBranches() {
  return useQuery({
    queryKey: ['shop', 'branches'],
    queryFn: () => shopFetch<ShopBranch[]>('/branches'),
    staleTime: 10 * 60_000,
  })
}

/** Branch every price, menu and time slot refers to: the customer's choice, or the first branch. */
export function useCurrentBranch(): ShopBranch | undefined {
  const { data: branches = [] } = useBranches()
  const id = resolveBranchId(branches.map((b) => b.id), useSavedBranchId())
  return branches.find((b) => b.id === id)
}
