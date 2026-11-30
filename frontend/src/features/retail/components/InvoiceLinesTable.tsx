import { Money } from '@/components/cenvo/Money'
import type { InvoiceDetail } from '@/lib/api/types'
import { formatDate, formatQuantity } from '@/lib/format'

const th = 'px-3 py-2 text-left text-caption font-medium text-ink-muted'
const num = 'px-3 text-right tabular-nums'

/** Goods of an invoice with serials, warranty end and what has been returned. */
export function InvoiceLinesTable({ invoice }: { invoice: InvoiceDetail }) {
  return (
    <div className="overflow-x-auto"><table className="w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
      <thead className="border-b border-line">
        <tr>
          <th className={th}>Sản phẩm</th>
          <th className={`${th} text-right`}>Số lượng</th>
          <th className={`${th} text-right`}>Đơn giá</th>
          <th className={`${th} text-right`}>Thành tiền</th>
          <th className={th}>Bảo hành đến</th>
          <th className={`${th} text-right`}>Đã trả</th>
        </tr>
      </thead>
      <tbody className="divide-y divide-line">
        {invoice.lines.map((line) => (
          <tr key={line.id} className="h-11 align-top">
            <td className="px-3 py-2">
              <span className="text-ink-muted">{line.productCode}</span> · <span className="font-medium">{line.productName}</span>
              {line.serials.length > 0 && (
                <p className="text-caption tabular-nums text-ink-muted">
                  Serial: {line.serials.map((s) => line.returnedSerials.includes(s) ? `${s} (đã trả)` : s).join(', ')}
                </p>
              )}
            </td>
            <td className={`${num} py-2`}>{formatQuantity(line.quantity)} {line.unitName}</td>
            <td className={`${num} py-2`}>
              <Money value={line.unitPrice} />
              {line.unitPrice !== line.listPrice && <p className="text-caption text-ink-muted">niêm yết <Money value={line.listPrice} /></p>}
            </td>
            <td className={`${num} py-2`}><Money value={line.amount} /></td>
            <td className="px-3 py-2 tabular-nums">{line.warrantyMonths > 0 ? formatDate(line.warrantyUntil) : '—'}</td>
            <td className={`${num} py-2`}>{line.returnedQuantity > 0 ? formatQuantity(line.returnedQuantity) : ''}</td>
          </tr>
        ))}
      </tbody>
      <tfoot className="border-t border-line">
        <tr className="h-11"><td className="px-3" colSpan={3}>Tiền hàng</td><td className={num}><Money value={invoice.subtotal} /></td><td colSpan={2} /></tr>
        {invoice.discount > 0 && <tr className="h-11"><td className="px-3" colSpan={3}>Giảm giá</td><td className={num}><Money value={-invoice.discount} /></td><td colSpan={2} /></tr>}
        <tr className="h-11 font-semibold"><td className="px-3" colSpan={3}>Tổng cộng</td><td className={num}><Money value={invoice.header.total} /></td><td colSpan={2} /></tr>
      </tfoot>
    </table></div>
  )
}
