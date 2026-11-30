import { Money } from '@/components/cenvo/Money'
import type { BranchProfit, ProfitLine, ProfitReport } from '@/lib/api/types'
import { monthLabel } from '../lib/months'
import { marginPercent } from '../lib/metrics'
import { STATEMENT, statementAmount, type StatementRow } from '../lib/profit'
import { ReportTable, th, thNum, tdNum } from './ReportTable'

/** Profit and loss statement: one column per month, the period total last. */
export function StatementTable({ report }: { report: ProfitReport }) {
  const columns: { key: string; label: string; line: ProfitLine }[] = [
    ...report.chainMonths.map((m) => ({ key: m.month, label: monthLabel(m.month), line: m.line })),
    ...(report.chainMonths.length > 1 ? [{ key: 'total', label: 'Cộng', line: report.total }] : []),
  ]
  return (
    <ReportTable head={<><th className={th}>Khoản mục</th>{columns.map((c) => <th key={c.key} className={thNum}>{c.label}</th>)}</>}>
      {STATEMENT.map((row) => (
        <tr key={row.label} className={row.kind === 'total' ? 'font-semibold' : ''}>
          <td className={`px-4 ${row.kind === 'total' ? '' : 'pl-8 text-ink-muted'}`}>{row.label}</td>
          {columns.map((c) => <td key={c.key} className={tdNum}><StatementAmount row={row} line={c.line} /></td>)}
        </tr>
      ))}
    </ReportTable>
  )
}

function StatementAmount({ row, line }: { row: StatementRow; line: ProfitLine }) {
  const amount = statementAmount(row, line)
  return amount === 0 ? <span className="text-ink-muted">—</span> : <Money value={amount} />
}

/** Branches side by side for the owner: who earns, who costs. */
export function BranchProfitTable({ branches }: { branches: BranchProfit[] }) {
  return (
    <ReportTable head={<>
      <th className={th}>Chi nhánh</th><th className={thNum}>Doanh thu</th><th className={thNum}>Lãi gộp</th>
      <th className={thNum}>Chi phí</th><th className={thNum}>Thu khác</th><th className={thNum}>Lãi ròng</th>
      <th className={thNum}>Biên lãi ròng</th>
    </>}>
      {branches.map((b) => (
        <tr key={b.branchId}>
          <td className="px-4">{b.branchName}</td>
          <td className={tdNum}><Money value={b.total.sales.revenue} /></td>
          <td className={tdNum}><Money value={b.total.sales.grossProfit} /></td>
          <td className={tdNum}><Money value={-b.total.expenses} /></td>
          <td className={tdNum}><Money value={b.total.otherIncome} /></td>
          <td className={`${tdNum} font-semibold`}><Money value={b.total.netProfit} /></td>
          <td className={`${tdNum} text-ink-muted`}>{percentText(marginPercent(b.total.netProfit, b.total.sales.revenue))}</td>
        </tr>
      ))}
    </ReportTable>
  )
}

function percentText(percent: number | null): string {
  return percent === null ? '—' : `${percent}%`
}
