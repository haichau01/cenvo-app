import type { InputHTMLAttributes } from 'react'

interface FieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'onChange'> {
  label: string
  onChange: (value: string) => void
}

/** Labelled text input, 48px tall, 16px text (iOS does not zoom). */
export function Field({ label, onChange, ...rest }: FieldProps) {
  return (
    <label className="flex flex-col gap-1">
      <span className="font-medium">{label}</span>
      <input {...rest} onChange={(e) => onChange(e.target.value)} className="h-12 rounded-[6px] border border-line px-3 text-base" />
    </label>
  )
}
