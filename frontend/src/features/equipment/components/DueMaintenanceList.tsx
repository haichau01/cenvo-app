import { Link } from 'react-router'
import { StatusPill } from '@/components/cenvo/StatusPill'
import type { DueMaintenance } from '@/lib/api/types'
import { DUE_STATUS, dueText } from '../lib/labels'

/** Maintenance that needs doing now: the only "lane" accent on the equipment screen. */
export function DueMaintenanceList({ items }: { items: DueMaintenance[] }) {
  if (items.length === 0) return null
  return (
    <section aria-labelledby="due-title" className="mb-6 rounded-(--radius-panel) border-l-4 border-lane bg-surface p-4">
      <h2 id="due-title" className="mb-3 font-display text-block font-semibold">Cần bảo trì ({items.length})</h2>
      <ul className="divide-y divide-line">
        {items.map((item) => (
          <li key={item.planId} className="flex h-12 items-center gap-4">
            <StatusPill {...DUE_STATUS[item.status]} />
            <Link to={`/thiet-bi/${item.assetId}`} className="font-medium hover:underline">
              {item.assetName} <span className="text-ink-muted">{item.assetCode}</span>
            </Link>
            <span>{item.planName}</span>
            <span className="ml-auto tabular-nums text-ink-muted">{dueText(item.daysLeft, item.runHoursLeft)}</span>
          </li>
        ))}
      </ul>
    </section>
  )
}
