import { Money } from '@/components/cenvo/Money'
import { AmountInput } from '@/components/ui/AmountInput'
import { QuantityStepper } from '@/components/ui/QuantityStepper'
import type { SaleProduct } from '@/lib/api/types'
import { unitPrice, type CartLine } from '../lib/cart'

interface CartLinesProps {
  lines: CartLine[]
  products: Map<string, SaleProduct>
  onChange: (productId: string, patch: Partial<CartLine>) => void
  onRemove: (productId: string) => void
  onPickSerials: (productId: string) => void
}

/** Lines of the sale being built. Serial products change quantity by picking units, not with the stepper. */
export function CartLines({ lines, products, onChange, onRemove, onPickSerials }: CartLinesProps) {
  if (lines.length === 0) return <p className="py-8 text-center text-ink-muted">Chọn sản phẩm bên trái để thêm vào hóa đơn.</p>
  return (
    <ul className="flex flex-col divide-y divide-line">
      {lines.map((line) => {
        const product = products.get(line.productId)
        const price = unitPrice(line, product)
        return (
          <li key={line.productId} className="flex flex-col gap-2 py-3">
            <div className="flex items-start justify-between gap-2">
              <p className="font-medium">{product?.name ?? 'Sản phẩm'}</p>
              <button type="button" aria-label={`Bỏ ${product?.name}`} onClick={() => onRemove(line.productId)}
                className="flex size-10 shrink-0 items-center justify-center rounded-(--radius-control) text-xl text-ink-muted hover:bg-stop/10 hover:text-stop">×</button>
            </div>
            <div className="flex flex-wrap items-center gap-3">
              {product?.hasSerial
                ? <button type="button" onClick={() => onPickSerials(line.productId)}
                    className="h-12 shrink-0 whitespace-nowrap rounded-(--radius-control) border border-line px-3 font-medium tabular-nums hover:bg-concrete">
                    {line.quantity} máy · Đổi serial
                  </button>
                : <QuantityStepper label={product?.name ?? ''} min={1} value={line.quantity}
                    onChange={(quantity) => onChange(line.productId, { quantity })} />}
              <div className="w-32 shrink-0"><AmountInput aria-label={`Đơn giá ${product?.name}`} value={price}
                onChange={(value) => onChange(line.productId, { priceOverride: value === product?.price ? null : value })} /></div>
              <Money value={Math.round(price * line.quantity)} className="ml-auto font-semibold" />
            </div>
            {line.serials.length > 0 && <p className="text-caption tabular-nums text-ink-muted">Serial: {line.serials.join(', ')}</p>}
            {line.priceOverride !== null && <p className="text-caption text-ink-muted">Giá niêm yết <Money value={product?.price ?? 0} /> — cần quản lý duyệt</p>}
          </li>
        )
      })}
    </ul>
  )
}
