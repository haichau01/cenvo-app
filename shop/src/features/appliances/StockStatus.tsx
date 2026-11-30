import type { ShopStock } from '@/lib/api/types'

const STATUS: Record<ShopStock, { label: string; dot: string }> = {
  InStock: { label: 'Còn hàng', dot: 'bg-go' },
  Low: { label: 'Sắp hết hàng', dot: 'bg-lane' },
  OutOfStock: { label: 'Hết hàng', dot: 'bg-stop' },
}

/** Stock as customers see it: a dot + words, never a number (and never colour alone). */
export function StockStatus({ stock }: { stock: ShopStock }) {
  const { label, dot } = STATUS[stock]
  return (
    <span className="inline-flex items-center gap-1.5 text-caption text-ink-muted">
      <span aria-hidden className={`size-2 rounded-full ${dot}`} />
      {label}
    </span>
  )
}
