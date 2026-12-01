// Same rules as frontend/src/lib/format.ts (staff app).
const vnd = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 })
const MINUS = '−'

/** "85.000" — the number part of an amount; the ₫ sign is rendered separately by <Money>. */
export function formatVndNumber(value: number): string {
  const text = vnd.format(Math.abs(Math.round(value)))
  return value < 0 ? `${MINUS}${text}` : text
}

/** "12 tháng", "2 năm" — warranty as people say it. */
export function formatMonths(months: number): string {
  return months % 12 === 0 ? `${months / 12} năm` : `${months} tháng`
}
