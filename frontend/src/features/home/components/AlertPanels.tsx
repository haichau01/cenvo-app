import { Link } from 'react-router'
import type { AlertGroup } from '@/lib/api/types'
import { ALERTS } from '../lib/compare'

/** One panel per kind of alert; a group with items gets the lane stripe and its first lines, an empty one says all is fine. */
export function AlertPanels({ groups }: { groups: AlertGroup[] }) {
  return (
    <section aria-label="Cần chú ý" className="grid gap-4 md:grid-cols-2">
      {groups.map((group) => <AlertPanel key={group.kind} group={group} />)}
    </section>
  )
}

function AlertPanel({ group }: { group: AlertGroup }) {
  const meta = ALERTS[group.kind]
  const hasItems = group.count > 0
  return (
    <div className={`rounded-(--radius-panel) bg-surface p-5 ${hasItems ? 'border-l-4 border-lane' : ''}`}>
      <div className="mb-2 flex items-baseline justify-between gap-3">
        <h3 className="font-display text-block font-semibold">{meta.title}</h3>
        <span className="font-display text-xl font-bold tabular-nums">{group.count}</span>
      </div>
      {hasItems ? (
        <>
          <ul className="flex flex-col gap-1.5">
            {group.items.map((item) => (
              <li key={`${item.title}-${item.detail}`} className="text-sm">
                <span className="font-medium">{item.title}</span>
                <span className="text-ink-muted"> · {item.detail}</span>
              </li>
            ))}
          </ul>
          <Link to={meta.to} className="mt-3 inline-flex min-h-11 items-center text-sm font-semibold text-ink underline underline-offset-4">
            {meta.action}{group.count > group.items.length ? ` (còn ${group.count - group.items.length})` : ''}
          </Link>
        </>
      ) : <p className="text-sm text-ink-muted">Không có gì cần xử lý.</p>}
    </div>
  )
}
