import { useState, type SyntheticEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import type { SaleProduct } from '@/lib/api/types'
import { useInStockSerials } from '../api/sales'

interface SerialPickerDialogProps {
  product: SaleProduct
  selected: string[]
  onConfirm: (serials: string[]) => void
  onClose: () => void
}

/** Picks the exact units being sold. A scanner types the code and Enter, which ticks it. */
export function SerialPickerDialog({ product, selected, onConfirm, onClose }: SerialPickerDialogProps) {
  const serials = useInStockSerials(product.id)
  const [picked, setPicked] = useState<string[]>(selected)
  const [scan, setScan] = useState('')
  const [scanError, setScanError] = useState<string | null>(null)
  const available = serials.data ?? []

  const toggle = (serial: string) =>
    setPicked((current) => current.includes(serial) ? current.filter((s) => s !== serial) : [...current, serial])

  function handleScan(event: SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    const code = scan.trim().toUpperCase()
    if (!code) return
    if (!available.some((s) => s.serialNo === code)) {
      setScanError(`Serial ${code} không có trong kho chi nhánh này.`)
      return
    }
    setScanError(null)
    if (!picked.includes(code)) setPicked([...picked, code])
    setScan('')
  }

  return (
    <Dialog open onClose={onClose} title={`Chọn serial · ${product.name}`}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button disabled={picked.length === 0} onClick={() => onConfirm(picked)}>Chọn {picked.length} máy</Button>
      </>}>
      <form onSubmit={handleScan} className="mb-3">
        <TextField label="Quét hoặc gõ serial" value={scan} autoFocus onChange={(event) => setScan(event.target.value)}
          error={scanError ?? undefined} />
      </form>
      <FormError message={serials.error?.message} />
      {serials.data && available.length === 0 && (
        <p className="text-ink-muted">Hết máy trong kho. Nhập hàng (phiếu nhập có serial) trước khi bán.</p>
      )}
      <ul className="flex max-h-72 flex-col gap-1 overflow-y-auto">
        {available.map((serial) => (
          <li key={serial.id}>
            <label className="flex h-12 cursor-pointer items-center gap-3 rounded-(--radius-control) px-2 hover:bg-concrete">
              <input type="checkbox" className="size-5" checked={picked.includes(serial.serialNo)} onChange={() => toggle(serial.serialNo)} />
              <span className="font-medium tabular-nums">{serial.serialNo}</span>
              <span className="text-caption text-ink-muted">{serial.warehouseName}</span>
            </label>
          </li>
        ))}
      </ul>
    </Dialog>
  )
}
