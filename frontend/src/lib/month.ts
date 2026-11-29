/** "Tháng 11/2026" */
export function monthTitle(month: string): string {
  const [year, m] = month.split('-')
  return `Tháng ${Number(m)}/${year}`
}

/** First day of the month `offset` months away from the month of `date` (yyyy-MM-dd). */
export function shiftMonth(date: string, offset: number): string {
  const [year, month] = date.split('-').map(Number)
  const d = new Date(Date.UTC(year, month - 1 + offset, 1))
  return d.toISOString().slice(0, 10)
}
