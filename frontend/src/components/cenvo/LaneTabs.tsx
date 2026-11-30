import { laneTabPanelId } from '@/lib/laneTabs'

export interface LaneTab<K extends string> {
  key: K
  label: string
  count: number
  /** Lane colour class (same as the lane's title dot / card stripe). */
  stripe: string
}

/**
 * Phones only: a kanban board shows one lane at a time; this row picks it and shows each lane's count.
 * Pair with `laneHiddenOnPhone` on the lane sections and `id={laneTabPanelId(key)}`.
 */
export function LaneTabs<K extends string>({ label, lanes, active, onChange }:
  { label: string; lanes: LaneTab<K>[]; active: K; onChange: (key: K) => void }) {
  return (
    <div role="tablist" aria-label={label} className="grid shrink-0 auto-cols-fr grid-flow-col gap-1 px-2 pt-2 sm:hidden">
      {lanes.map((lane) => (
        <button key={lane.key} type="button" role="tab" aria-selected={active === lane.key}
          aria-controls={laneTabPanelId(lane.key)} onClick={() => onChange(lane.key)}
          className={`flex min-h-12 flex-col items-center justify-center rounded-(--radius-control) px-1 text-caption font-medium
            ${active === lane.key ? 'bg-surface text-ink' : 'text-ink-muted'}`}>
          <span className="flex items-center gap-1">
            <span aria-hidden className={`size-2 rounded-full ${lane.stripe}`} />
            <span className="font-display text-base font-semibold tabular-nums">{lane.count}</span>
          </span>
          <span className="line-clamp-1">{lane.label}</span>
        </button>
      ))}
    </div>
  )
}

