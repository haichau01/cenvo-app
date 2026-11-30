import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { MoneyField } from '@/components/ui/MoneyField'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { RetailCustomer } from '@/lib/api/types'
import { useGroups, useSaveCustomer } from '../api/sales'

interface CustomerFormDialogProps {
  customer?: RetailCustomer
  /** Only managers may set the credit limit (the server ignores it from others). */
  canSetCredit: boolean
  onSaved: (id: string) => void
  onClose: () => void
}

export function CustomerFormDialog({ customer, canSetCredit, onSaved, onClose }: CustomerFormDialogProps) {
  const groups = useGroups()
  const save = useSaveCustomer()
  const [form, setForm] = useState({
    name: customer?.name ?? '', phone: customer?.phone ?? '', groupId: customer?.groupId ?? '', address: customer?.address ?? '',
    taxCode: customer?.taxCode ?? '', creditLimit: customer?.creditLimit ?? 0, note: customer?.note ?? '',
  })
  const set = (patch: Partial<typeof form>) => setForm({ ...form, ...patch })

  function handleSave() {
    const input = { ...form, groupId: form.groupId || null, address: form.address || null, taxCode: form.taxCode || null, note: form.note || null }
    save.mutate({ id: customer?.id, input }, { onSuccess: onSaved })
  }

  return (
    <Dialog open onClose={onClose} title={customer ? 'Sửa khách hàng' : 'Thêm khách hàng'}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={save.isPending} disabled={!form.name.trim() || !form.phone.trim()} onClick={handleSave}>Lưu khách</Button>
      </>}>
      <div className="grid grid-cols-2 gap-4">
        <TextField label="Tên khách / cửa hàng" value={form.name} autoFocus maxLength={200} onChange={(e) => set({ name: e.target.value })} />
        <TextField label="Số điện thoại" inputMode="tel" value={form.phone} onChange={(e) => set({ phone: e.target.value })} />
        <SelectField label="Nhóm giá" value={form.groupId} onChange={(groupId) => set({ groupId })} placeholder="Giá bán lẻ"
          options={(groups.data ?? []).map((g) => ({ value: g.id, label: g.name }))} />
        <TextField label="Mã số thuế" value={form.taxCode} maxLength={20} onChange={(e) => set({ taxCode: e.target.value })} />
        <TextField label="Địa chỉ" className="col-span-2" value={form.address} maxLength={500} onChange={(e) => set({ address: e.target.value })} />
        {canSetCredit && <MoneyField label="Hạn mức nợ (0 = không cho nợ)" value={form.creditLimit} onChange={(creditLimit) => set({ creditLimit })} />}
        <TextField label="Ghi chú" value={form.note} maxLength={1000} onChange={(e) => set({ note: e.target.value })} />
      </div>
      <FormError message={save.error?.message} />
    </Dialog>
  )
}
