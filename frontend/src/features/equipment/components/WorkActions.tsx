import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { WorkDetail } from '@/lib/api/types'
import { vnDate } from '@/lib/format'
import { useAssignRepair, useCancelWork, useCompleteRepair } from '../api/works'
import { toPartInputs } from '../lib/parts'
import { WorkCostFields, type WorkCost } from './WorkCostFields'

interface ActionProps { work: WorkDetail; onDone: () => void }

export function AssignForm({ work, onDone }: ActionProps) {
  const assign = useAssignRepair()
  const [name, setName] = useState(work.assigneeName ?? '')
  return (
    <div className="flex flex-col gap-3 border-t border-line pt-4">
      <TextField label="Người hoặc đơn vị sửa" required maxLength={200} value={name} autoFocus
        onChange={(e) => setName(e.target.value)} placeholder="Ví dụ: anh Hùng, Điện máy Phát Đạt" />
      <FormError message={assign.error?.message} />
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onDone}>Để sau</Button>
        <Button busy={assign.isPending} disabled={!name.trim()}
          onClick={() => assign.mutate({ id: work.id, assigneeName: name }, { onSuccess: () => { toast.success(`Đã giao ${name}`); onDone() } })}>
          Giao sửa
        </Button>
      </div>
    </div>
  )
}

export function CompleteForm({ work, onDone }: ActionProps) {
  const complete = useCompleteRepair()
  const [today] = useState(() => vnDate(Date.now()))
  const [cost, setCost] = useState<WorkCost>({ doneOn: today, laborCost: 0, note: '', parts: [] })

  function handleComplete() {
    const input = { doneOn: cost.doneOn, laborCost: cost.laborCost, note: cost.note || null, parts: toPartInputs(cost.parts) }
    complete.mutate({ id: work.id, input }, { onSuccess: () => { toast.success(`Đã hoàn tất ${work.code}`); onDone() } })
  }

  return (
    <div className="flex flex-col gap-4 border-t border-line pt-4">
      <WorkCostFields value={cost} onChange={setCost} today={today} minDate={vnDate(work.reportedAt)} />
      <FormError message={complete.error?.message} />
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onDone}>Để sau</Button>
        <Button busy={complete.isPending} onClick={handleComplete}>Hoàn tất sửa</Button>
      </div>
    </div>
  )
}

export function CancelForm({ work, onDone }: ActionProps) {
  const cancel = useCancelWork()
  const [reason, setReason] = useState('')
  return (
    <div className="flex flex-col gap-3 border-t border-line pt-4">
      {work.status === 'Done' && work.parts.length > 0 && <p className="text-ink-muted">Phụ tùng đã xuất sẽ được trả lại kho.</p>}
      <TextField label="Lý do hủy" required maxLength={500} value={reason} autoFocus onChange={(e) => setReason(e.target.value)} />
      <FormError message={cancel.error?.message} />
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onDone}>Để sau</Button>
        <Button variant="danger" busy={cancel.isPending} disabled={!reason.trim()}
          onClick={() => cancel.mutate({ id: work.id, reason }, { onSuccess: () => { toast.success(`Đã hủy ${work.code}`); onDone() } })}>
          Hủy phiếu
        </Button>
      </div>
    </div>
  )
}
