import { MoneyField } from '@/components/ui/MoneyField'
import { TextField } from '@/components/ui/TextField'
import type { PartRow } from '../lib/parts'
import { PartRows } from './PartRows'

export interface WorkCost {
  doneOn: string
  laborCost: number
  note: string
  parts: PartRow[]
}

/** Shared by "complete repair" and "record maintenance": when, how much, which parts. */
export function WorkCostFields({ value, onChange, minDate, today }: {
  value: WorkCost
  onChange: (value: WorkCost) => void
  minDate?: string
  today: string
}) {
  const set = (changes: Partial<WorkCost>) => onChange({ ...value, ...changes })
  return (
    <>
      <div className="grid grid-cols-2 gap-4">
        <TextField label="Ngày thực hiện" type="date" required min={minDate} max={today} value={value.doneOn}
          onChange={(e) => set({ doneOn: e.target.value })} />
        <MoneyField label="Tiền công, chi phí ngoài" value={value.laborCost} onChange={(laborCost) => set({ laborCost })} />
      </div>
      <PartRows rows={value.parts} onChange={(parts) => set({ parts })} />
      <TextField label="Ghi chú" maxLength={2000} value={value.note} onChange={(e) => set({ note: e.target.value })} />
    </>
  )
}
