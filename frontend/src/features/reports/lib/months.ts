/** A range of calendar months, as yyyy-MM (both included). */
export interface MonthRange {
  from: string
  to: string
}

/** Most months the profit report shows at once (the server enforces the same limit). */
export const MAX_MONTHS = 12

export function monthOf(date: string): string {
  return date.slice(0, 7)
}

export function addMonths(month: string, count: number): string {
  const [year, m] = month.split('-').map(Number)
  const index = year * 12 + (m - 1) + count
  return `${Math.floor(index / 12)}-${String((index % 12) + 1).padStart(2, '0')}`
}

/** Every month from `from` to `to`; empty when the range is reversed. */
export function monthsOf(range: MonthRange): string[] {
  const months: string[] = []
  for (let month = range.from; month <= range.to; month = addMonths(month, 1)) months.push(month)
  return months
}

/** "11/2026" from "2026-11" or "2026-11-01". */
export function monthLabel(month: string): string {
  return `${month.slice(5, 7)}/${month.slice(0, 4)}`
}

/** Keeps a picked range valid: never reversed, never longer than MAX_MONTHS (the other end follows). */
export function clampMonths(range: MonthRange, changed: 'from' | 'to'): MonthRange {
  let { from, to } = range
  if (from > to) [from, to] = changed === 'from' ? [from, from] : [to, to]
  if (monthsOf({ from, to }).length > MAX_MONTHS) {
    if (changed === 'from') to = addMonths(from, MAX_MONTHS - 1)
    else from = addMonths(to, -(MAX_MONTHS - 1))
  }
  return { from, to }
}
