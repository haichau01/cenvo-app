import { controlClass } from '@/components/ui/fieldStyles'
import { clampMonths, type MonthRange } from '../lib/months'

interface MonthPickerProps {
  value: MonthRange
  /** yyyy-MM of today: later months cannot be picked. */
  thisMonth: string
  onChange: (range: MonthRange) => void
}

/** From / to month, at most 12 months apart (the other end follows when the range would break). */
export function MonthPicker({ value, thisMonth, onChange }: MonthPickerProps) {
  const handleChange = (end: 'from' | 'to', month: string) => {
    if (month) onChange(clampMonths({ ...value, [end]: month }, end))
  }
  return (
    <div className="mb-6 flex flex-wrap items-end gap-3">
      <label className="flex flex-col gap-1.5 text-sm font-medium">Từ tháng
        <input type="month" value={value.from} max={thisMonth} className={controlClass}
          onChange={(event) => handleChange('from', event.target.value)} />
      </label>
      <label className="flex flex-col gap-1.5 text-sm font-medium">Đến tháng
        <input type="month" value={value.to} max={thisMonth} className={controlClass}
          onChange={(event) => handleChange('to', event.target.value)} />
      </label>
    </div>
  )
}
