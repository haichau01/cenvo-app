import { Money } from './Money'

interface PhoneCartBarProps {
  title: string
  /** Second line, e.g. "3 món". */
  detail?: string
  /** Omitted while the bill cannot be priced (loading, closed elsewhere). */
  total?: number
  onOpen: () => void
}

/**
 * Phones only: the bill panel does not fit beside the goods, so this bar pinned under them keeps the total
 * on screen and opens the full bill with one tap.
 */
export function PhoneCartBar({ title, detail, total, onOpen }: PhoneCartBarProps) {
  return (
    <button type="button" onClick={onOpen}
      className="flex h-16 w-full min-w-0 shrink-0 items-center gap-3 border-t-4 border-(--module) bg-surface px-4 text-left sm:hidden">
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="truncate font-display font-semibold">{title}</span>
        {detail && <span className="text-caption text-ink-muted tabular-nums">{detail}</span>}
      </span>
      {total !== undefined && <Money value={total} className="amount text-2xl" />}
      <span className="flex h-12 shrink-0 items-center rounded-(--radius-control) bg-(--module) px-4 font-semibold text-white">
        Xem đơn
      </span>
    </button>
  )
}
