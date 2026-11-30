import { Money } from '@/components/cenvo/Money'
import type { Payslip } from '@/lib/api/types'
import { formatDate, formatQuantity } from '@/lib/format'
import { entryLabel, entrySign, payLines } from '../lib/payroll'

/** How one payslip adds up: work facts, pay lines, the listed entries and the net pay. Same on the owner's and the staff screen. */
export function PayslipDetail({ slip }: { slip: Payslip }) {
  const facts: [string, string][] = [
    ['Ngày công tính lương', `${formatQuantity(slip.paidDays)}/${slip.daysInMonth}`],
    ['Ngày làm thường', String(slip.workDays)],
    ['Ngày lễ đi làm / nghỉ', `${slip.holidaysWorked} / ${slip.holidaysOff}`],
    ['Nghỉ phép có lương', `${slip.paidLeaveDays} ngày`],
    ['Nghỉ không lương', `${slip.unpaidLeaveShifts} ca`],
    ['Vắng ca đã xếp', String(slip.absentShifts)],
    ['Đi muộn', `${slip.lateCount} lần`],
  ]
  return (
    <div className="flex flex-col gap-4">
      <dl className="grid grid-cols-2 gap-x-4 gap-y-1 text-table sm:grid-cols-3">
        {facts.map(([label, value]) => (
          <div key={label}>
            <dt className="text-caption text-ink-muted">{label}</dt>
            <dd className="font-medium tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>
      <div className="overflow-x-auto"><table className="w-full text-table">
        <tbody className="divide-y divide-line">
          {payLines(slip).map((line) => (
            <tr key={line.label} className="h-11">
              <td className="py-1.5 pr-3">
                {line.label}
                {line.note && <p className="text-caption text-ink-muted">{line.note}</p>}
              </td>
              <td className="py-1.5 text-right font-medium"><Money value={line.amount} /></td>
            </tr>
          ))}
        </tbody>
        <tfoot>
          <tr className="border-t-2 border-ink">
            <th scope="row" className="py-2 text-left font-display text-block font-semibold">Thực lĩnh</th>
            <td className="py-2 text-right font-display text-block font-semibold"><Money value={slip.netPay} /></td>
          </tr>
        </tfoot>
      </table></div>
      {slip.entries.length > 0 && <Entries slip={slip} />}
    </div>
  )
}

function Entries({ slip }: { slip: Payslip }) {
  return (
    <section>
      <h3 className="mb-1 text-caption font-medium text-ink-muted">Chi tiết thưởng, phạt, tạm ứng</h3>
      <ul className="divide-y divide-line text-table">
        {slip.entries.map((entry, index) => (
          <li key={index} className="flex items-start justify-between gap-3 py-1.5">
            <div>
              <p>{entryLabel(entry.kind)} · {entry.description}</p>
              <p className="text-caption text-ink-muted">
                {formatDate(entry.date)}{entry.recordedByName && ` · ${entry.recordedByName} ghi`}
              </p>
            </div>
            <Money value={entrySign(entry.kind) * entry.amount} />
          </li>
        ))}
      </ul>
    </section>
  )
}
