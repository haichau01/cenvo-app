import { useState } from 'react'
import { LaneTabs } from '@/components/cenvo/LaneTabs'
import { laneHiddenOnPhone, laneTabPanelId } from '@/lib/laneTabs'
import type { KitchenTicket } from '@/lib/api/types'
import { useNow } from '@/lib/useNow'
import { groupByStatus, KITCHEN_COLUMNS, type QueueStatus } from '../lib/kitchen'
import { KitchenCard } from './KitchenCard'

interface KitchenBoardProps {
  tickets: KitchenTicket[]
  freshIds: ReadonlySet<string>
  onForward: (ticket: KitchenTicket) => void
  onBack: (ticket: KitchenTicket) => void
}

/** Three columns left → right: waiting, being made, ready to serve. Phones show one column at a time, picked by tabs. */
export function KitchenBoard({ tickets, freshIds, onForward, onBack }: KitchenBoardProps) {
  const now = useNow()
  const groups = groupByStatus(tickets)
  const [phoneLane, setPhoneLane] = useState<QueueStatus>('Sent')
  const tabs = KITCHEN_COLUMNS.map((column) =>
    ({ key: column.status, label: column.title, count: groups[column.status].length, stripe: column.stripe }))

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <LaneTabs label="Cột pha chế" lanes={tabs} active={phoneLane} onChange={setPhoneLane} />
      <div className="grid min-h-0 flex-1 grid-cols-3 gap-4 p-4 max-sm:grid-cols-1 max-sm:p-2">
        {KITCHEN_COLUMNS.map((column) => (
          <section key={column.status} id={laneTabPanelId(column.status)} aria-labelledby={`col-${column.status}`}
            className={`flex min-h-0 flex-col ${laneHiddenOnPhone(column.status, phoneLane)}`}>
            <h2 id={`col-${column.status}`} className="mb-3 flex items-center gap-2 font-display text-block font-semibold text-ink max-sm:sr-only">
              <span aria-hidden className={`size-3 rounded-full ${column.stripe}`} />
              {column.title}
              <span className="tabular-nums text-ink-muted">{groups[column.status].length}</span>
            </h2>
            <ul className="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto pb-4">
              {groups[column.status].map((ticket) => (
                <KitchenCard key={ticket.lineId} ticket={ticket} column={column} now={now}
                  fresh={freshIds.has(ticket.lineId)} onForward={onForward} onBack={onBack} />
              ))}
              {groups[column.status].length === 0 && <li className="py-6 text-center text-ink-muted">Không có món</li>}
            </ul>
          </section>
        ))}
      </div>
    </div>
  )
}
