import { Money } from '@/components/cenvo/Money'
import type { BranchToday } from '@/lib/api/types'
import { changeText, compareToYesterday } from '../lib/compare'

const th = 'px-4 py-2.5 text-left text-caption font-medium text-ink-muted'
const thNum = `${th} text-right`
const tdNum = 'px-4 text-right tabular-nums'

/** Owner's chain view: every branch today, side by side. */
export function BranchTodayTable({ branches }: { branches: BranchToday[] }) {
  return (
    <section aria-label="Các chi nhánh hôm nay" className="overflow-x-auto rounded-(--radius-panel) bg-surface p-5">
      <h2 className="mb-3 font-display text-block font-semibold">Các chi nhánh hôm nay</h2>
      <table className="stack-table w-full text-table">
        <thead className="border-b border-line">
          <tr>
            <th className={th}>Chi nhánh</th><th className={thNum}>Cà phê</th><th className={thNum}>Rửa xe</th>
            <th className={thNum}>Gia dụng</th><th className={thNum}>Tổng</th><th className={th}>So với hôm qua</th>
            <th className={thNum}>Xe chờ</th><th className={thNum}>Đơn mở</th>
          </tr>
        </thead>
        <tbody className="[&>tr]:h-11 [&>tr]:border-b [&>tr]:border-line [&>tr:last-child]:border-0">
          {branches.map((b) => (
            <tr key={b.branchId}>
              <td className="px-4 font-medium">{b.branchName}</td>
              <td data-label="Cà phê" className={tdNum}><Money value={b.today.cafeRevenue} /></td>
              <td data-label="Rửa xe" className={tdNum}><Money value={b.today.washRevenue + b.today.membershipRevenue} /></td>
              <td data-label="Gia dụng" className={tdNum}><Money value={b.today.retailRevenue} /></td>
              <td data-label="Tổng" className={`${tdNum} font-semibold`}><Money value={b.today.revenue} /></td>
              <td data-label="So với hôm qua" className="px-4 text-ink-muted">{changeText(compareToYesterday(b.today.revenue, b.yesterday.revenue))}</td>
              <td data-label="Xe chờ" className={tdNum}>{b.live.carsWaiting}</td>
              <td data-label="Đơn mở" className={tdNum}>{b.live.openOrders}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
