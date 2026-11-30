import { useSyncExternalStore } from 'react'

const STORAGE_KEY = 'cenvo-shop:branch'
const listeners = new Set<() => void>()

/** The branch the customer last chose, if it still exists; otherwise the first branch. */
export function resolveBranchId(branchIds: readonly string[], savedId: string | null): string | null {
  if (savedId && branchIds.includes(savedId)) return savedId
  return branchIds[0] ?? null
}

function savedBranchId(): string | null {
  try {
    return localStorage.getItem(STORAGE_KEY)
  } catch {
    return null // private browsing may block storage: fall back to the first branch
  }
}

export function chooseBranch(id: string) {
  try {
    localStorage.setItem(STORAGE_KEY, id)
  } catch {
    // not remembered across visits, still applied for this page
  }
  listeners.forEach((notify) => notify())
}

function subscribe(notify: () => void) {
  listeners.add(notify)
  return () => listeners.delete(notify)
}

/** Raw saved choice; pair it with `resolveBranchId` and the live branch list. */
export function useSavedBranchId(): string | null {
  return useSyncExternalStore(subscribe, savedBranchId)
}
