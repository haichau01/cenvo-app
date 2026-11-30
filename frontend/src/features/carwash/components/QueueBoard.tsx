import { useState } from 'react'
import { LaneTabs } from '@/components/cenvo/LaneTabs'
import { laneHiddenOnPhone, laneTabPanelId } from '@/lib/laneTabs'
import type { QueueTicket } from '@/lib/api/types'
import { useNow } from '@/lib/useNow'
import { estimatedWait } from '../lib/queue'
import { groupByStatus, WASH_COLUMNS, type BoardStatus, type CardAction } from '../lib/status'
import { QueueCard } from './QueueCard'

/** Washing bays working in parallel — used only for the waiting-time hint. */
const WASH_BAYS = 2

interface QueueBoardProps {
  tickets: QueueTicket[]
  freshIds: ReadonlySet<string>
  canTakePayment: boolean
  onOpen: (ticket: QueueTicket) => void
  onAction: (ticket: QueueTicket, action: NonNullable<CardAction>) => void
}

/** Four lanes left → right; cards stacked in arrival order. Phones show one lane at a time, picked by tabs. */
export function QueueBoard({ tickets, freshIds, canTakePayment, onOpen, onAction }: QueueBoardProps) {
  const now = useNow()
  const groups = groupByStatus(tickets)
  const [phoneLane, setPhoneLane] = useState<BoardStatus>('Waiting')
  const tabs = WASH_COLUMNS.map((column) =>
    ({ key: column.status, label: column.shortTitle, count: groups[column.status].length, stripe: column.stripe }))

  return (
    <div className="flex min-h-0 flex-1 flex-col">
      <LaneTabs label="Làn rửa xe" lanes={tabs} active={phoneLane} onChange={setPhoneLane} />
      <div className="grid min-h-0 flex-1 grid-cols-4 gap-4 p-4 max-sm:grid-cols-1 max-sm:p-2">
        {WASH_COLUMNS.map((column) => (
          <section key={column.status} id={laneTabPanelId(column.status)} aria-labelledby={`lane-${column.status}`}
            className={`flex min-h-0 flex-col ${laneHiddenOnPhone(column.status, phoneLane)}`}>
            <h2 id={`lane-${column.status}`} className="mb-3 flex items-center gap-2 font-display text-block font-semibold text-ink max-sm:sr-only">
              <span aria-hidden className={`size-3 rounded-full ${column.stripe}`} />
              {column.title}
              <span className="tabular-nums text-ink-muted">{groups[column.status].length}</span>
            </h2>
            <ul className="flex min-h-0 flex-1 flex-col gap-3 overflow-y-auto pb-4">
              {groups[column.status].map((ticket) => (
                <QueueCard key={ticket.id} ticket={ticket} column={column} now={now} canTakePayment={canTakePayment}
                  waitEstimate={column.status === 'Waiting' ? estimatedWait(tickets, ticket.id, now, WASH_BAYS) : null}
                  fresh={freshIds.has(ticket.id)} onOpen={onOpen} onAction={onAction} />
              ))}
              {groups[column.status].length === 0 && <li className="py-6 text-center text-ink-muted">Không có xe</li>}
            </ul>
          </section>
        ))}
      </div>
    </div>
  )
}
