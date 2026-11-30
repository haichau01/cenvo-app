import { Link } from 'react-router'
import { Money } from '@/components/cenvo/Money'
import type { BranchToday } from '@/lib/api/types'

/** What is open right now, summed over the branches shown. Waiting cars wear the lane colour: they need someone. */
export function LiveStrip({ branches }: { branches: BranchToday[] }) {
  const total = (pick: (b: BranchToday) => number) => branches.reduce((sum, b) => sum + pick(b), 0)
  const waiting = total((b) => b.live.carsWaiting)
  return (
    <section aria-label="Đang diễn ra" className="flex flex-wrap gap-3">
      <LiveItem to="/pos" label="Đơn đang mở" value={total((b) => b.live.openOrders)}
        extra={<Money value={total((b) => b.live.openOrdersTotal)} />} />
      <LiveItem to="/rua-xe" label="Xe đang chờ" value={waiting} attention={waiting > 0} />
      <LiveItem to="/rua-xe" label="Xe đang rửa" value={total((b) => b.live.carsWashing)} />
      <LiveItem to="/rua-xe" label="Xe chờ khách lấy" value={total((b) => b.live.carsReady)} />
    </section>
  )
}

interface LiveItemProps {
  to: string
  label: string
  value: number
  attention?: boolean
  extra?: React.ReactNode
}

function LiveItem({ to, label, value, attention = false, extra }: LiveItemProps) {
  return (
    <Link to={to} className={`flex min-h-12 items-center gap-3 rounded-(--radius-control) px-4 py-2 ${attention ? 'bg-lane text-ink' : 'bg-surface text-ink'}`}>
      <span className="font-display text-2xl font-bold tabular-nums">{value}</span>
      <span className="text-sm font-medium">{label}</span>
      {extra && <span className="text-sm text-ink-muted">{extra}</span>}
    </Link>
  )
}
