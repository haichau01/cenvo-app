import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { CashFund, InvoiceDetail, InvoiceLine } from '@/lib/api/types'
import { formatQuantity } from '@/lib/format'
import { useCreateReturn } from '../api/sales'
import { FUND_OPTIONS } from '../lib/labels'

interface Picked {
  quantity: number
  serials: string[]
}

/** Customer returns goods from this invoice. The server values them, lowers the debt and refunds any overpayment. */
export function ReturnDialog({ invoice, onClose }: { invoice: InvoiceDetail; onClose: () => void }) {
  const [picked, setPicked] = useState<Record<string, Picked>>({})
  const [reason, setReason] = useState('')
  const [fund, setFund] = useState<CashFund>('Cash')
  const create = useCreateReturn()
  const open = invoice.lines.filter((l) => l.quantity > l.returnedQuantity)
  const lines = Object.entries(picked).filter(([, p]) => p.quantity > 0)

  const set = (lineId: string, value: Picked) => setPicked({ ...picked, [lineId]: value })

  function handleSubmit() {
    create.mutate({
      invoiceId: invoice.header.id, reason, refundFund: fund,
      lines: lines.map(([invoiceLineId, p]) => ({ invoiceLineId, quantity: p.quantity, serials: p.serials.length ? p.serials : null })),
    }, { onSuccess: onClose })
  }

  return (
    <Dialog open onClose={onClose} title={`Trả hàng · ${invoice.header.code}`} className="w-[min(40rem,calc(100vw-2rem))]"
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={create.isPending} disabled={lines.length === 0 || !reason.trim()} onClick={handleSubmit}>Nhận hàng trả</Button>
      </>}>
      <ul className="flex flex-col divide-y divide-line">
        {open.map((line) => <ReturnLine key={line.id} line={line} value={picked[line.id]} onChange={(v) => set(line.id, v)} />)}
      </ul>
      <div className="mt-4 grid grid-cols-2 gap-4">
        <TextField label="Lý do trả" value={reason} maxLength={500} onChange={(e) => setReason(e.target.value)} />
        <SelectField label="Hoàn tiền từ quỹ (nếu khách đã trả dư)" value={fund} onChange={(v) => setFund(v as CashFund)} options={FUND_OPTIONS} />
      </div>
      <FormError message={create.error?.message} />
    </Dialog>
  )
}

function ReturnLine({ line, value, onChange }: { line: InvoiceLine; value: Picked | undefined; onChange: (value: Picked) => void }) {
  const remaining = line.quantity - line.returnedQuantity
  const current = value ?? { quantity: 0, serials: [] }
  if (line.serials.length > 0) {
    const left = line.serials.filter((s) => !line.returnedSerials.includes(s))
    const toggle = (serial: string) => {
      const serials = current.serials.includes(serial) ? current.serials.filter((s) => s !== serial) : [...current.serials, serial]
      onChange({ quantity: serials.length, serials })
    }
    return (
      <li className="py-3">
        <p className="font-medium">{line.productName}</p>
        <div className="mt-1 flex flex-wrap gap-3">
          {left.map((serial) => (
            <label key={serial} className="flex h-12 items-center gap-2 tabular-nums">
              <input type="checkbox" className="size-5" checked={current.serials.includes(serial)} onChange={() => toggle(serial)} />
              {serial}
            </label>
          ))}
        </div>
      </li>
    )
  }
  return (
    <li className="flex items-center justify-between gap-3 py-3">
      <span className="font-medium">{line.productName} <span className="text-caption text-ink-muted">còn {formatQuantity(remaining)}</span></span>
      <input type="number" min={0} max={remaining} inputMode="numeric" aria-label={`Số lượng trả ${line.productName}`}
        value={current.quantity || ''} onChange={(e) => onChange({ quantity: Math.min(Number(e.target.value), remaining), serials: [] })}
        className="h-12 w-24 rounded-(--radius-control) border border-line px-3 text-right tabular-nums" />
    </li>
  )
}
