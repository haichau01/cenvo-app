import { useMemo, useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { TextField } from '@/components/ui/TextField'
import type { SaleProduct } from '@/lib/api/types'
import { searchBy } from '@/lib/search'
import { warrantyText } from '../lib/labels'

const MAX_ROWS = 60

/** Merchandise with the chosen customer's price. Searching ignores Vietnamese accents. */
export function ProductList({ products, onPick }: { products: SaleProduct[]; onPick: (product: SaleProduct) => void }) {
  const [query, setQuery] = useState('')
  const shown = useMemo(
    () => (query.trim() ? searchBy(products, query, (p) => [p.name, p.code], MAX_ROWS) : products.slice(0, MAX_ROWS)),
    [products, query],
  )
  return (
    <section className="flex min-h-0 flex-col gap-3">
      <TextField label="Tìm sản phẩm" placeholder="Tên hoặc mã hàng" value={query} autoFocus
        onChange={(event) => setQuery(event.target.value)} />
      {shown.length === 0 && <EmptyState title="Không tìm thấy hàng" description="Thử gõ tên ngắn hơn hoặc mã hàng." />}
      <ul className="grid min-h-0 grid-cols-[repeat(auto-fill,minmax(14rem,1fr))] content-start gap-2 overflow-y-auto">
        {shown.map((product) => (
          <li key={product.id}>
            <button type="button" onClick={() => onPick(product)}
              className="flex min-h-24 w-full flex-col items-start gap-1 rounded-(--radius-panel) border border-line bg-surface px-3 py-2
                text-left hover:bg-concrete active:bg-line/60 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-foam">
              <span className="font-medium">{product.name}</span>
              <span className="text-caption text-ink-muted">
                {product.code} · {warrantyText(product.warrantyMonths)}{product.hasSerial && ' · có serial'}
              </span>
              <Money value={product.price} className="mt-auto font-display text-lg font-semibold" />
            </button>
          </li>
        ))}
      </ul>
    </section>
  )
}
