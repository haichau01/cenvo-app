import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { RetailCustomer } from '@/lib/api/types'
import { isManager } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { useDebounced } from '@/lib/useDebounced'
import { useCollect } from '../api/money'
import { useCustomers } from '../api/sales'
import { CustomerFormDialog } from '../components/CustomerFormDialog'
import { PayDialog } from '../components/PayDialog'

/** Appliance customers (shared by the chain) with what each owes this branch; add, edit, collect debt. */
export function CustomersPage() {
  const manager = isManager(useSession()!.user)
  const [q, setQ] = useState('')
  const [owingOnly, setOwingOnly] = useState(false)
  const customers = useCustomers(useDebounced(q.trim()), owingOnly)
  const [editing, setEditing] = useState<RetailCustomer | 'new' | null>(null)
  const [collecting, setCollecting] = useState<RetailCustomer | null>(null)
  const collect = useCollect()

  return (
    <>
      <PageHeader title="Khách hàng gia dụng" description="Dùng chung cả chuỗi; số nợ là nợ ở chi nhánh này."
        actions={<Button onClick={() => setEditing('new')}>Thêm khách</Button>} />
      <div className="mb-4 flex flex-wrap items-end gap-4">
        <TextField label="Tìm" placeholder="Tên hoặc số điện thoại" className="w-full sm:w-80" value={q} onChange={(e) => setQ(e.target.value)} />
        <label className="flex h-12 items-center gap-2">
          <input type="checkbox" className="size-5" checked={owingOnly} onChange={(e) => setOwingOnly(e.target.checked)} />
          Chỉ khách còn nợ
        </label>
      </div>
      <FormError message={customers.error?.message} />
      {customers.data?.length === 0 && (
        <EmptyState title="Chưa có khách" description="Thêm khách sỉ, đại lý để dùng bảng giá nhóm và bán nợ."
          action={<Button onClick={() => setEditing('new')}>Thêm khách</Button>} />
      )}
      {customers.data && customers.data.length > 0 && (
        <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
          <thead className="border-b border-line text-caption text-ink-muted">
            <tr>
              <th className="px-3 py-2 text-left font-medium">Khách</th>
              <th className="px-3 py-2 text-left font-medium">Điện thoại</th>
              <th className="px-3 py-2 text-left font-medium">Nhóm giá</th>
              <th className="px-3 py-2 text-right font-medium">Hạn mức nợ</th>
              <th className="px-3 py-2 text-right font-medium">Đang nợ</th>
              <th className="w-48" />
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {customers.data.map((c) => (
              <tr key={c.id} className="h-12">
                <td className="px-3 font-medium">{c.name}</td>
                <td data-label="Điện thoại" className="px-3 tabular-nums">{c.phone}</td>
                <td data-label="Nhóm giá" className="px-3">{c.groupName ?? <span className="text-ink-muted">Giá bán lẻ</span>}</td>
                <td data-label="Hạn mức nợ" className="px-3 text-right"><Money value={c.creditLimit} /></td>
                <td data-label="Đang nợ" className="px-3 text-right">{c.debt > 0 && <Money value={c.debt} className="font-semibold text-stop" />}</td>
                <td data-actions className="px-2 text-right">
                  {c.debt > 0 && <Button variant="secondary" onClick={() => setCollecting(c)}>Thu nợ</Button>}
                  <Button variant="ghost" onClick={() => setEditing(c)}>Sửa</Button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {editing && (
        <CustomerFormDialog customer={editing === 'new' ? undefined : editing} canSetCredit={manager}
          onClose={() => setEditing(null)} onSaved={() => { setEditing(null); toast.success('Đã lưu khách hàng.') }} />
      )}
      {collecting && (
        <PayDialog title={`Thu nợ · ${collecting.name}`} owedLabel="Khách đang nợ" owed={collecting.debt} confirmLabel="Thu nợ"
          busy={collect.isPending} error={collect.error?.message} onClose={() => setCollecting(null)}
          onConfirm={(v) => collect.mutate({ customerId: collecting.id, ...v }, {
            onSuccess: () => { setCollecting(null); toast.success('Đã thu nợ — trừ vào hóa đơn cũ nhất trước.') },
          })} />
      )}
    </>
  )
}
