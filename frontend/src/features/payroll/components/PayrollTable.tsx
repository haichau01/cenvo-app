import { Money } from '@/components/cenvo/Money'
import { StatusPill } from '@/components/cenvo/StatusPill'
import type { PayrollMonth, Payslip } from '@/lib/api/types'
import { formatQuantity } from '@/lib/format'
import { payslipStatus } from '../lib/payroll'

const money = 'px-3 text-right'

/** One row per person: the parts of the pay and the net. A row opens its payslip. */
export function PayrollTable({ month, onOpen }: { month: PayrollMonth; onOpen: (slip: Payslip) => void }) {
  return (
    <div className="overflow-x-auto rounded-(--radius-panel) bg-surface">
      <table className="w-full min-w-[960px] text-table">
        <thead className="border-b border-line text-caption text-ink-muted">
          <tr>
            <th className="px-3 py-2 text-left font-medium">Nhân viên</th>
            <th className="px-3 py-2 text-right font-medium">Ngày công</th>
            <th className="px-3 py-2 text-right font-medium">Lương và phụ cấp</th>
            <th className="px-3 py-2 text-right font-medium">Tăng ca</th>
            <th className="px-3 py-2 text-right font-medium">Hoa hồng</th>
            <th className="px-3 py-2 text-right font-medium">Thưởng − phạt</th>
            <th className="px-3 py-2 text-right font-medium">Tạm ứng</th>
            <th className="px-3 py-2 text-right font-medium">Thực lĩnh</th>
            <th className="px-3 py-2 text-left font-medium">{month.isLocked ? 'Trả lương' : 'Cần xem'}</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-line">
          {month.payslips.map((slip) => (
            <tr key={slip.employeeId} className="h-11 cursor-pointer hover:bg-concrete/60" onClick={() => onOpen(slip)}>
              <td className="px-3">
                <button type="button" className="text-left font-medium underline-offset-2 hover:underline focus-visible:outline-2
                  focus-visible:outline-offset-2 focus-visible:outline-foam" onClick={(e) => { e.stopPropagation(); onOpen(slip) }}>
                  {slip.employeeName}
                </button>
                {slip.position && <span className="ml-2 text-caption text-ink-muted">{slip.position}</span>}
              </td>
              <td className="px-3 text-right tabular-nums">{formatQuantity(slip.paidDays)}/{slip.daysInMonth}</td>
              <td className={money}><Amount value={slip.basePay + slip.allowancePay} /></td>
              <td className={money}><Amount value={slip.overtimePay} /></td>
              <td className={money}><Amount value={slip.commission - slip.commissionReversal} /></td>
              <td className={money}><Amount value={slip.bonus - slip.penalty} /></td>
              <td className={money}><Amount value={-slip.advance} /></td>
              <td className={`${money} font-semibold`}><Money value={slip.netPay} /></td>
              <td className="px-3"><RowState locked={month.isLocked} slip={slip} /></td>
            </tr>
          ))}
        </tbody>
        <tfoot className="border-t-2 border-ink">
          <tr className="h-11">
            <th scope="row" className="px-3 text-left font-semibold">{month.payslips.length} người</th>
            <td colSpan={6} />
            <td className={`${money} font-display text-block font-semibold`}><Money value={month.totalNet} /></td>
            <td />
          </tr>
        </tfoot>
      </table>
    </div>
  )
}

function RowState({ locked, slip }: { locked: boolean; slip: Payslip }) {
  if (locked) {
    const status = payslipStatus(slip)
    return <StatusPill label={status.label} tone={status.tone} />
  }
  if (slip.warnings.length === 0) return null
  return <StatusPill label={`${slip.warnings.length} việc`} tone="lane" />
}

/** Zero shows as a dash so the amounts that matter stand out. */
function Amount({ value }: { value: number }) {
  if (value === 0) return <span className="text-ink-muted" aria-label="0 ₫">—</span>
  return <Money value={value} />
}
