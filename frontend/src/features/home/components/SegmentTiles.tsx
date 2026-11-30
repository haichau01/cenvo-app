import { Money } from '@/components/cenvo/Money'
import type { SalesFigures } from '@/lib/api/types'
import { changeText, compareToYesterday } from '../lib/compare'

interface Segment {
  label: string
  /** Module stripe colour class: Cà phê = robusta, Rửa xe = foam, the rest = ink. */
  stripe: string
  revenue: (f: SalesFigures) => number
  count: (f: SalesFigures) => string
}

const SEGMENTS: Segment[] = [
  { label: 'Cả quán', stripe: 'border-ink', revenue: (f) => f.revenue, count: (f) => `Lãi gộp ${grossShare(f)}` },
  { label: 'Cà phê', stripe: 'border-robusta', revenue: (f) => f.cafeRevenue, count: (f) => `${f.cafeOrders} hóa đơn` },
  { label: 'Rửa xe', stripe: 'border-foam', revenue: (f) => f.washRevenue + f.membershipRevenue, count: (f) => `${f.washTickets} xe` },
  { label: 'Gia dụng', stripe: 'border-ink-muted', revenue: (f) => f.retailRevenue, count: (f) => `${f.retailInvoices} hóa đơn` },
]

function grossShare(f: SalesFigures): string {
  return f.revenue > 0 ? `${Math.round((f.grossProfit / f.revenue) * 100)}%` : '—'
}

/** Today's money per business, each against yesterday in words (never colour alone). */
export function SegmentTiles({ today, yesterday }: { today: SalesFigures; yesterday: SalesFigures }) {
  return (
    <section aria-label="Doanh thu hôm nay" className="grid grid-cols-2 gap-4 lg:grid-cols-4">
      {SEGMENTS.map((segment, index) => {
        const amount = segment.revenue(today)
        return (
          // Phones: the shop total takes the full row so its big figure fits; the odd last tile fills its row too.
          <div key={segment.label} className={`flex min-w-0 flex-col gap-1 rounded-(--radius-panel) border-l-4 bg-surface p-5 max-sm:p-4 ${segment.stripe}
            ${index === 0 ? 'max-sm:col-span-2' : ''} max-sm:last:col-span-2`}>
            <p className="text-caption text-ink-muted">{segment.label}</p>
            <Money value={amount}
              className={index === 0 ? 'font-display text-amount font-bold max-sm:text-[2.25rem]' : 'font-display text-2xl font-bold max-sm:text-xl'} />
            <p className="text-caption text-ink-muted">{segment.count(today)}</p>
            <p className="text-caption text-ink">{changeText(compareToYesterday(amount, segment.revenue(yesterday)))}</p>
          </div>
        )
      })}
    </section>
  )
}
