import { formatVndNumber } from '@/lib/format'

/** VND amount: "85.000 ₫" — tabular digits, ₫ after the number at 0.7em (design system). */
export function Money({ value, className = '' }: { value: number; className?: string }) {
  return (
    <span className={`whitespace-nowrap tabular-nums ${className}`}>
      {formatVndNumber(value)}
      <span className="ml-[0.15em] text-[0.7em]">₫</span>
    </span>
  )
}
