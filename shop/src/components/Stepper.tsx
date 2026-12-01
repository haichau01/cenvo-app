import { Minus, Plus } from 'lucide-react'

interface StepperProps {
  value: number
  min: number
  max: number
  label: string
  onChange: (value: number) => void
}

/** − 2 + with 48px targets (one thumb). */
export function Stepper({ value, min, max, label, onChange }: StepperProps) {
  return (
    <div role="group" aria-label={label} className="inline-flex items-center rounded-full border border-line">
      <button type="button" aria-label="Bớt" disabled={value <= min} onClick={() => onChange(value - 1)}
        className="flex size-12 items-center justify-center rounded-full disabled:text-line">
        <Minus aria-hidden className="size-4" />
      </button>
      <span className="min-w-6 text-center font-semibold tabular-nums" aria-live="polite">{value}</span>
      <button type="button" aria-label="Thêm" disabled={value >= max} onClick={() => onChange(value + 1)}
        className="flex size-12 items-center justify-center rounded-full disabled:text-line">
        <Plus aria-hidden className="size-4" />
      </button>
    </div>
  )
}
