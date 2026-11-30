import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { MoneyField } from '@/components/ui/MoneyField'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { CashDirection, CashFund } from '@/lib/api/types'
import { useAddEntry } from '../api/money'
import { FUND_OPTIONS } from '../lib/labels'

const DIRECTIONS = [{ value: 'In', label: 'Phiếu thu (thu khác)' }, { value: 'Out', label: 'Phiếu chi (chi khác)' }]

/** Manual receipt or payment: opening balance, deposits, rent, electricity… Sales and debts make their own entries. */
export function EntryDialog({ onClose }: { onClose: () => void }) {
  const add = useAddEntry()
  const [form, setForm] = useState({ direction: 'Out' as CashDirection, fund: 'Cash' as CashFund, amount: 0, partnerName: '', note: '' })
  const set = (patch: Partial<typeof form>) => setForm({ ...form, ...patch })

  function handleSave() {
    add.mutate({ ...form, partnerName: form.partnerName.trim() || null, note: form.note.trim(), at: null }, { onSuccess: onClose })
  }

  return (
    <Dialog open onClose={onClose} title="Lập phiếu thu / chi"
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={add.isPending} disabled={form.amount <= 0 || !form.note.trim()} onClick={handleSave}>Lưu phiếu</Button>
      </>}>
      <div className="grid grid-cols-2 gap-4">
        <SelectField label="Loại phiếu" value={form.direction} onChange={(v) => set({ direction: v as CashDirection })} options={DIRECTIONS} />
        <SelectField label="Quỹ" value={form.fund} onChange={(v) => set({ fund: v as CashFund })} options={FUND_OPTIONS} />
        <div className="col-span-2"><MoneyField label="Số tiền" value={form.amount} onChange={(amount) => set({ amount })} /></div>
        <TextField label="Người nộp / nhận" value={form.partnerName} maxLength={200} onChange={(e) => set({ partnerName: e.target.value })} />
        <TextField label="Nội dung" value={form.note} maxLength={1000} placeholder="vd. Tiền điện tháng 11" onChange={(e) => set({ note: e.target.value })} />
      </div>
      <FormError message={add.error?.message} />
    </Dialog>
  )
}
