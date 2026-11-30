import { useState } from 'react'
import { useParams } from 'react-router'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import type { InvoiceDetail } from '@/lib/api/types'
import { isManager } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { formatDateTime } from '@/lib/format'
import { printContent } from '@/lib/print'
import { useCancelInvoice, useCancelReturn, useInvoice } from '../api/sales'
import { InvoiceLinesTable } from '../components/InvoiceLinesTable'
import { InvoiceSlip } from '../components/InvoiceSlip'
import { ReasonDialog } from '../components/ReasonDialog'
import { ReturnDialog } from '../components/ReturnDialog'
import { CASH_CATEGORY, DOC_STATUS, FUND, INVOICE_STATUS } from '../lib/labels'

/** One invoice: goods with serials and warranty, money taken, returns; print, take a return or cancel (managers). */
export function InvoicePage() {
  const { id = '' } = useParams()
  const invoice = useInvoice(id)
  const manager = isManager(useSession()!.user)
  const [dialog, setDialog] = useState<'return' | 'cancel' | null>(null)
  const [cancelReturnId, setCancelReturnId] = useState<string | null>(null)
  const cancel = useCancelInvoice()
  const cancelReturn = useCancelReturn()

  if (invoice.error) return <FormError message={invoice.error.message} />
  if (!invoice.data) return <p className="text-ink-muted">Đang tải hóa đơn…</p>
  const data = invoice.data
  const { header } = data
  const issued = header.status === 'Issued'

  return (
    <>
      <PageHeader title={`Hóa đơn ${header.code}`}
        description={`${formatDateTime(header.issuedAt)} · ${header.customerName ?? 'Khách lẻ'} · ${header.sellerName}`}
        actions={<>
          <Button variant="secondary" onClick={() => void printContent(<InvoiceSlip invoice={data} printedAt={new Date().toISOString()} />)}>In hóa đơn</Button>
          {manager && issued && <Button variant="secondary" onClick={() => setDialog('return')}>Trả hàng</Button>}
          {manager && issued && <Button variant="danger" onClick={() => setDialog('cancel')}>Hủy hóa đơn</Button>}
        </>} />
      <div className="mb-4 flex flex-wrap items-center gap-6">
        <StatusPill {...INVOICE_STATUS[header.status]} />
        <Fact label="Tổng" value={header.total} />
        <Fact label="Đã trả hàng" value={header.returned} />
        <Fact label="Đã thu" value={header.paid} />
        <Fact label="Còn nợ" value={header.due} strong />
        {data.approvedByName && <span className="text-caption text-ink-muted">Giá duyệt bởi {data.approvedByName}</span>}
        {data.cancelReason && <span className="text-stop">Lý do hủy: {data.cancelReason}</span>}
      </div>
      <InvoiceLinesTable invoice={data} />
      <Payments invoice={data} />
      {data.returns.length > 0 && (
        <section className="mt-6">
          <h2 className="mb-2 font-display text-block font-semibold">Phiếu trả hàng</h2>
          <ul className="flex flex-col divide-y divide-line rounded-(--radius-panel) bg-surface">
            {data.returns.map((r) => (
              <li key={r.id} className="flex min-h-12 flex-wrap items-center gap-x-4 gap-y-1 px-3 py-2">
                <span className="font-display font-semibold tabular-nums">{r.code}</span>
                <span className="tabular-nums">{formatDateTime(r.at)}</span>
                <span className="min-w-0 flex-1">{r.reason}</span>
                <StatusPill {...DOC_STATUS[r.status]} />
                <span>Giá trị <Money value={r.total} /> · Hoàn <Money value={r.refund} /></span>
                {manager && r.status === 'Posted' && <Button variant="ghost" onClick={() => setCancelReturnId(r.id)}>Hủy phiếu</Button>}
              </li>
            ))}
          </ul>
        </section>
      )}
      {dialog === 'return' && <ReturnDialog invoice={data} onClose={() => setDialog(null)} />}
      {dialog === 'cancel' && (
        <ReasonDialog title={`Hủy hóa đơn ${header.code}`} confirmLabel="Hủy hóa đơn" busy={cancel.isPending} error={cancel.error?.message}
          description="Hàng và serial về lại kho, tiền đã thu được hủy khỏi sổ quỹ. Hóa đơn đã thu nợ hoặc trả hàng thì hủy các phiếu đó trước."
          onClose={() => setDialog(null)} onConfirm={(reason) => cancel.mutate({ id, reason }, { onSuccess: () => setDialog(null) })} />
      )}
      {cancelReturnId && (
        <ReasonDialog title="Hủy phiếu trả hàng" confirmLabel="Hủy phiếu trả" busy={cancelReturn.isPending} error={cancelReturn.error?.message}
          description="Hàng trả được ghi lại vào hóa đơn và xuất khỏi kho; tiền đã hoàn được hủy khỏi sổ quỹ."
          onClose={() => setCancelReturnId(null)}
          onConfirm={(reason) => cancelReturn.mutate({ id: cancelReturnId, reason }, { onSuccess: () => setCancelReturnId(null) })} />
      )}
    </>
  )
}

function Fact({ label, value, strong }: { label: string; value: number; strong?: boolean }) {
  return (
    <span className="flex flex-col">
      <span className="text-caption text-ink-muted">{label}</span>
      <Money value={value} className={strong && value > 0 ? 'font-display text-block font-semibold text-stop' : 'font-semibold'} />
    </span>
  )
}

function Payments({ invoice }: { invoice: InvoiceDetail }) {
  if (invoice.payments.length === 0) return null
  return (
    <section className="mt-6">
      <h2 className="mb-2 font-display text-block font-semibold">Tiền thu, hoàn</h2>
      <ul className="flex flex-col divide-y divide-line rounded-(--radius-panel) bg-surface">
        {invoice.payments.map((p) => (
          <li key={p.entryId} className="flex min-h-11 flex-wrap items-center gap-x-4 gap-y-1 px-3 py-2">
            <span className="font-display font-semibold tabular-nums">{p.code}</span>
            <span className="tabular-nums">{formatDateTime(p.at)}</span>
            <span className="min-w-0 flex-1">{CASH_CATEGORY[p.category]} · {FUND[p.fund]}</span>
            <Money value={p.amount} className="font-semibold" />
          </li>
        ))}
      </ul>
    </section>
  )
}
