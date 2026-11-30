import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { MoneyField } from '@/components/ui/MoneyField'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { CashFund } from '@/lib/api/types'
import { FUND_OPTIONS } from '../lib/labels'

export interface PayValues {
  fund: CashFund
  amount: number
  note: string | null
}

interface PayDialogProps {
  title: string
  /** "Khách đang nợ" / "Đang nợ nhà cung cấp". */
  owedLabel: string
  owed: number
  confirmLabel: string
  busy: boolean
  error: string | undefined
  onConfirm: (values: PayValues) => void
  onClose: () => void
}

/** Money in or out against a debt (collect from a customer, pay a supplier): fund + amount, prefilled with the full debt. */
export function PayDialog({ title, owedLabel, owed, confirmLabel, busy, error, onConfirm, onClose }: PayDialogProps) {
  const [fund, setFund] = useState<CashFund>('Cash')
  const [amount, setAmount] = useState(owed)
  const [note, setNote] = useState('')
  return (
    <Dialog open onClose={onClose} title={title}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={busy} disabled={amount <= 0 || amount > owed} onClick={() => onConfirm({ fund, amount, note: note.trim() || null })}>
          {confirmLabel}
        </Button>
      </>}>
      <p className="mb-4">{owedLabel}: <Money value={owed} className="font-semibold" /></p>
      <div className="flex flex-col gap-4">
        <MoneyField label="Số tiền" value={amount} autoFocus onChange={setAmount} />
        <SelectField label="Quỹ" value={fund} onChange={(v) => setFund(v as CashFund)} options={FUND_OPTIONS} />
        <TextField label="Ghi chú" value={note} maxLength={500} onChange={(e) => setNote(e.target.value)} />
      </div>
      <FormError message={error} />
    </Dialog>
  )
}
