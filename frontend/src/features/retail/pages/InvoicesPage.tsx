import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { formatShortDateTime } from '@/lib/format'
import { useDebounced } from '@/lib/useDebounced'
import { useInvoices } from '../api/sales'
import { INVOICE_STATUS } from '../lib/labels'

const linkButton = 'flex h-12 items-center rounded-(--radius-control) bg-ink px-4 font-medium text-white hover:brightness-110'

/** Appliance invoices of the branch, newest first; filter by code, customer or debt. */
export function InvoicesPage() {
  const navigate = useNavigate()
  const [q, setQ] = useState('')
  const [owingOnly, setOwingOnly] = useState(false)
  const invoices = useInvoices({ q: useDebounced(q.trim()), owingOnly })

  return (
    <>
      <PageHeader title="Hóa đơn gia dụng" actions={<Link to="/gia-dung/ban" className={linkButton}>Bán hàng</Link>} />
      <div className="mb-4 flex flex-wrap items-end gap-4">
        <TextField label="Tìm" placeholder="Mã hóa đơn, tên hoặc SĐT khách" className="w-full sm:w-80" value={q} onChange={(e) => setQ(e.target.value)} />
        <label className="flex h-12 items-center gap-2">
          <input type="checkbox" className="size-5" checked={owingOnly} onChange={(e) => setOwingOnly(e.target.checked)} />
          Chỉ hóa đơn còn nợ
        </label>
      </div>
      <FormError message={invoices.error?.message} />
      {invoices.data?.length === 0 && (
        <EmptyState title="Chưa có hóa đơn" description="Hóa đơn lập ở màn Bán hàng sẽ hiện ở đây."
          action={<Link to="/gia-dung/ban" className="font-medium underline">Bán hàng</Link>} />
      )}
      {invoices.data && invoices.data.length > 0 && (
        <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
          <thead className="border-b border-line text-caption text-ink-muted">
            <tr>
              <th className="px-3 py-2 text-left font-medium">Hóa đơn</th>
              <th className="px-3 py-2 text-left font-medium">Giờ</th>
              <th className="px-3 py-2 text-left font-medium">Khách</th>
              <th className="px-3 py-2 text-left font-medium">Người bán</th>
              <th className="px-3 py-2 text-left font-medium">Trạng thái</th>
              <th className="px-3 py-2 text-right font-medium">Tổng</th>
              <th className="px-3 py-2 text-right font-medium">Còn nợ</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {invoices.data.map((i) => (
              <tr key={i.id} className="h-11 cursor-pointer hover:bg-concrete" onClick={() => navigate(`/gia-dung/hoa-don/${i.id}`)}>
                <td className="px-3"><Link to={`/gia-dung/hoa-don/${i.id}`} className="font-display font-semibold tabular-nums hover:underline">{i.code}</Link></td>
                <td data-label="Giờ" className="px-3 tabular-nums">{formatShortDateTime(i.issuedAt)}</td>
                <td data-label="Khách" className="px-3">{i.customerName ?? <span className="text-ink-muted">Khách lẻ</span>}</td>
                <td data-label="Người bán" className="px-3">{i.sellerName}</td>
                <td data-label="Trạng thái" className="px-3"><StatusPill {...INVOICE_STATUS[i.status]} /></td>
                <td data-label="Tổng" className="px-3 text-right"><Money value={i.total} /></td>
                <td data-label="Còn nợ" className="px-3 text-right">{i.due > 0 && <Money value={i.due} className="font-semibold text-stop" />}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}
