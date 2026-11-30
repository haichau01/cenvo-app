import { Slip, SlipDivider, SlipFacts, SlipFooter, SlipRow } from '@/components/cenvo/Slip'
import type { InvoiceDetail } from '@/lib/api/types'
import { formatDate, formatDateTime, formatQuantity, formatVnd } from '@/lib/format'
import { FUND } from '../lib/labels'

/** Printed appliance invoice: goods with serials and warranty end date, money taken, what stays owed. */
export function InvoiceSlip({ invoice, printedAt }: { invoice: InvoiceDetail; printedAt: string }) {
  const { header } = invoice
  const store = invoice.branch ?? { name: 'Cenvo', address: null, phone: null }
  return (
    <Slip store={store} title={header.status === 'Cancelled' ? 'Hóa đơn đã hủy' : 'Hóa đơn bán hàng'}>
      <SlipFacts code={header.code} facts={[
        ['Giờ', formatDateTime(header.issuedAt)],
        ['Khách', header.customerName ? `${header.customerName} ${header.customerPhone ?? ''}` : 'Khách lẻ'],
        ['Người bán', header.sellerName],
      ]} />
      <SlipDivider />
      <ul className="flex flex-col gap-[1.5mm]">
        {invoice.lines.map((line) => (
          <li key={line.id}>
            <p className="font-semibold">{line.productName}</p>
            <div className="flex justify-between tabular-nums">
              <span>{formatQuantity(line.quantity)} × {formatVnd(line.unitPrice)}</span>
              <span>{formatVnd(line.amount)}</span>
            </div>
            {line.serials.length > 0 && <p className="pl-[2mm]">Serial: {line.serials.join(', ')}</p>}
            {line.warrantyMonths > 0 && <p className="pl-[2mm]">Bảo hành đến {formatDate(line.warrantyUntil)}</p>}
          </li>
        ))}
      </ul>
      <SlipDivider />
      <SlipRow label="Tiền hàng" value={formatVnd(invoice.subtotal)} />
      {invoice.discount > 0 && <SlipRow label="Giảm giá" value={`−${formatVnd(invoice.discount)}`} />}
      <SlipRow label="Tổng cộng" value={formatVnd(header.total)} strong />
      {invoice.payments.map((p) => <SlipRow key={p.entryId} label={FUND[p.fund]} value={formatVnd(p.amount)} />)}
      {header.due > 0 && <SlipRow label="Còn nợ" value={formatVnd(header.due)} strong />}
      <SlipFooter printedAt={printedAt}>
        <p>Giữ hóa đơn để được bảo hành. Cảm ơn quý khách!</p>
      </SlipFooter>
    </Slip>
  )
}
