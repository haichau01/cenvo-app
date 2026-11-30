import { ChevronDown, MapPin } from 'lucide-react'
import { chooseBranch } from '@/lib/branch'
import { useBranches, useCurrentBranch } from './api'

/** Header control: which branch the customer is ordering from. A native select keeps it one-thumb friendly. */
export function BranchPicker() {
  const { data: branches = [] } = useBranches()
  const current = useCurrentBranch()
  if (!current) return null

  return (
    <label className="relative flex min-h-12 min-w-0 items-center gap-1.5 text-ink">
      <MapPin aria-hidden className="size-4 shrink-0 text-ink-muted" />
      <span className="sr-only">Chi nhánh</span>
      <select
        value={current.id}
        onChange={(e) => chooseBranch(e.target.value)}
        className="min-w-0 appearance-none truncate bg-transparent pr-5 text-base font-medium"
      >
        {branches.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
      </select>
      <ChevronDown aria-hidden className="pointer-events-none absolute right-0 size-4 text-ink-muted" />
    </label>
  )
}
