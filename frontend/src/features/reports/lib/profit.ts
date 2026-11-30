import type { ProfitLine } from '@/lib/api/types'

/** How a statement row reads: a heading-level total, a plain line, or a cost (shown as a negative). */
export type StatementKind = 'total' | 'income' | 'cost'

export interface StatementRow {
  label: string
  kind: StatementKind
  value: (line: ProfitLine) => number
}

/**
 * The profit and loss statement, top to bottom: each business's gross profit, then operating costs, then net profit.
 * Costs are listed as positive amounts by the server; the table shows them with a minus sign.
 */
export const STATEMENT: StatementRow[] = [
  { label: 'Doanh thu', kind: 'total', value: (l) => l.sales.revenue },
  { label: 'Lãi gộp cà phê', kind: 'income', value: (l) => l.sales.cafeGross },
  { label: 'Lãi gộp rửa xe', kind: 'income', value: (l) => l.sales.washGross },
  { label: 'Lãi gộp gia dụng', kind: 'income', value: (l) => l.sales.retailGross },
  { label: 'Lãi gộp', kind: 'total', value: (l) => l.sales.grossProfit },
  { label: 'Lương', kind: 'cost', value: (l) => l.payroll },
  { label: 'Sửa chữa, bảo trì', kind: 'cost', value: (l) => l.equipmentWork },
  { label: 'Khấu hao thiết bị', kind: 'cost', value: (l) => l.depreciation },
  { label: 'Hao hụt, xuất dùng, lệch kiểm kê', kind: 'cost', value: (l) => l.stockLoss },
  { label: 'Chi khác (sổ quỹ)', kind: 'cost', value: (l) => l.otherExpense },
  { label: 'Thu khác (sổ quỹ)', kind: 'income', value: (l) => l.otherIncome },
  { label: 'Lãi ròng', kind: 'total', value: (l) => l.netProfit },
]

/** The amount as it appears in the statement: costs carry a minus sign. */
export function statementAmount(row: StatementRow, line: ProfitLine): number {
  const value = row.value(line)
  return row.kind === 'cost' ? -value : value
}
