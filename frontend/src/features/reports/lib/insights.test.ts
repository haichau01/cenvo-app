import { describe, expect, it } from 'vitest'
import type { ProfitLine } from '@/lib/api/types'
import { addMonths, clampMonths, monthLabel, monthsOf } from './months'
import { STATEMENT, statementAmount } from './profit'

describe('months', () => {
  it('steps across year ends', () => {
    expect(addMonths('2026-11', 2)).toBe('2027-01')
    expect(addMonths('2026-01', -1)).toBe('2025-12')
    expect(monthsOf({ from: '2026-11', to: '2027-02' })).toEqual(['2026-11', '2026-12', '2027-01', '2027-02'])
    expect(monthLabel('2026-03-01')).toBe('03/2026')
  })

  it('keeps a picked range ordered and at most 12 months', () => {
    expect(clampMonths({ from: '2026-12', to: '2026-10' }, 'from')).toEqual({ from: '2026-12', to: '2026-12' })
    expect(clampMonths({ from: '2026-12', to: '2026-10' }, 'to')).toEqual({ from: '2026-10', to: '2026-10' })
    expect(clampMonths({ from: '2025-01', to: '2026-06' }, 'to')).toEqual({ from: '2025-07', to: '2026-06' })
    expect(clampMonths({ from: '2025-01', to: '2026-06' }, 'from')).toEqual({ from: '2025-01', to: '2025-12' })
  })
})

describe('profit statement', () => {
  const line = {
    sales: { revenue: 1000, cafeGross: 300, washGross: 200, retailGross: 100, grossProfit: 600 },
    payroll: 250, equipmentWork: 0, depreciation: 50, stockLoss: 0, otherExpense: 0, otherIncome: 20, netProfit: 320,
  } as unknown as ProfitLine

  it('shows costs as negatives and income as is', () => {
    const payroll = STATEMENT.find((row) => row.label === 'Lương')!
    const income = STATEMENT.find((row) => row.label === 'Thu khác (sổ quỹ)')!
    expect(statementAmount(payroll, line)).toBe(-250)
    expect(statementAmount(income, line)).toBe(20)
  })

  it('ends with the net profit', () => {
    expect(STATEMENT.at(-1)!.value(line)).toBe(320)
  })
})
