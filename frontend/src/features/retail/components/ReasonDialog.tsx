import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'

interface ReasonDialogProps {
  title: string
  description: string
  confirmLabel: string
  label?: string
  busy: boolean
  error: string | undefined
  onConfirm: (text: string) => void
  onClose: () => void
}

/** One required text (cancel reason, repair result) before a step that cannot be undone silently. */
export function ReasonDialog({ title, description, confirmLabel, label = 'Lý do', busy, error, onConfirm, onClose }: ReasonDialogProps) {
  const [text, setText] = useState('')
  return (
    <Dialog open onClose={onClose} title={title}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button variant="danger" busy={busy} disabled={!text.trim()} onClick={() => onConfirm(text.trim())}>{confirmLabel}</Button>
      </>}>
      <p className="mb-4 text-ink-muted">{description}</p>
      <TextField label={label} value={text} autoFocus maxLength={500} onChange={(e) => setText(e.target.value)} />
      <FormError message={error} />
    </Dialog>
  )
}
