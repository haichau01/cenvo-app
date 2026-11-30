import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { toast } from '@/components/ui/toastStore'
import type { Payable, Receivable } from '@/lib/api/types'
import { formatDate } from '@/lib/format'
import { useCollect, usePayables, usePaySupplier, useReceivables } from '../api/money'
import { PayDialog } from '../components/PayDialog'

const th = 'px-3 py-2 text-left font-medium'

/** Managers: what customers owe this branch, and what this branch owes suppliers (purchase receipts − payments). */
export function DebtsPage() {
  const receivables = useReceivables()
  const payables = usePayables()
  const collect = useCollect()
  const pay = usePaySupplier()
  const [collecting, setCollecting] = useState<Receivable | null>(null)
  const [paying, setPaying] = useState<Payable | null>(null)

  return (
    <>
      <PageHeader title="Công nợ" description="Phải thu từ khách gia dụng và phải trả nhà cung cấp của chi nhánh." />
      <section className="mb-8">
        <h2 className="mb-2 font-display text-block font-semibold">Phải thu khách hàng</h2>
        <FormError message={receivables.error?.message} />
        {receivables.data?.length === 0 && <EmptyState title="Không khách nào còn nợ" />}
        {receivables.data && receivables.data.length > 0 && (
          <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
            <thead className="border-b border-line text-caption text-ink-muted">
              <tr><th className={th}>Khách</th><th className={th}>Điện thoại</th><th className={th}>Hóa đơn nợ</th>
                <th className={th}>Nợ từ ngày</th><th className={`${th} text-right`}>Đang nợ</th><th className="w-32" /></tr>
            </thead>
            <tbody className="divide-y divide-line">
              {receivables.data.map((r) => (
                <tr key={r.customerId} className="h-12">
                  <td className="px-3 font-medium">{r.customerName}</td>
                  <td data-label="Điện thoại" className="px-3 tabular-nums">{r.customerPhone}</td>
                  <td data-label="Hóa đơn nợ" className="px-3 tabular-nums">{r.invoiceCount}</td>
                  <td data-label="Nợ từ ngày" className="px-3 tabular-nums">{formatDate(r.oldestInvoiceAt)}</td>
                  <td data-label="Đang nợ" className="px-3 text-right"><Money value={r.debt} className="font-semibold text-stop" /></td>
                  <td data-actions className="px-2 text-right"><Button variant="secondary" onClick={() => setCollecting(r)}>Thu nợ</Button></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
      <section>
        <h2 className="mb-2 font-display text-block font-semibold">Phải trả nhà cung cấp</h2>
        <FormError message={payables.error?.message} />
        {payables.data?.length === 0 && <EmptyState title="Không nợ nhà cung cấp nào" description="Phiếu nhập mua có chọn nhà cung cấp sẽ ghi nợ ở đây." />}
        {payables.data && payables.data.length > 0 && (
          <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
            <thead className="border-b border-line text-caption text-ink-muted">
              <tr><th className={th}>Nhà cung cấp</th><th className={`${th} text-right`}>Tiền hàng nhập</th>
                <th className={`${th} text-right`}>Đã trả</th><th className={`${th} text-right`}>Còn nợ</th><th className="w-32" /></tr>
            </thead>
            <tbody className="divide-y divide-line">
              {payables.data.map((p) => (
                <tr key={p.supplierId} className="h-12">
                  <td className="px-3"><span className="text-ink-muted">{p.supplierCode}</span> · <span className="font-medium">{p.supplierName}</span></td>
                  <td data-label="Tiền hàng nhập" className="px-3 text-right"><Money value={p.purchased} /></td>
                  <td data-label="Đã trả" className="px-3 text-right"><Money value={p.paid} /></td>
                  <td data-label="Còn nợ" className="px-3 text-right"><Money value={p.balance} className="font-semibold" /></td>
                  <td data-actions className="px-2 text-right">{p.balance > 0 && <Button variant="secondary" onClick={() => setPaying(p)}>Trả tiền</Button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
      {collecting && (
        <PayDialog title={`Thu nợ · ${collecting.customerName}`} owedLabel="Khách đang nợ" owed={collecting.debt} confirmLabel="Thu nợ"
          busy={collect.isPending} error={collect.error?.message} onClose={() => setCollecting(null)}
          onConfirm={(v) => collect.mutate({ customerId: collecting.customerId, ...v }, {
            onSuccess: () => { setCollecting(null); toast.success('Đã thu nợ.') },
          })} />
      )}
      {paying && (
        <PayDialog title={`Trả tiền · ${paying.supplierName}`} owedLabel="Đang nợ nhà cung cấp" owed={paying.balance} confirmLabel="Lập phiếu chi"
          busy={pay.isPending} error={pay.error?.message} onClose={() => setPaying(null)}
          onConfirm={(v) => pay.mutate({ supplierId: paying.supplierId, ...v }, {
            onSuccess: () => { setPaying(null); toast.success('Đã lập phiếu chi trả nhà cung cấp.') },
          })} />
      )}
    </>
  )
}
