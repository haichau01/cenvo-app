import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { MaintenancePlan } from '@/lib/api/types'
import { vnDate } from '@/lib/format'
import { useRecordMaintenance } from '../api/works'
import { toPartInputs } from '../lib/parts'
import { WorkCostFields, type WorkCost } from './WorkCostFields'

/** Record a maintenance already done — for a plan (resets its due date) or a one-off job. */
export function MaintenanceDialog({ assetId, plan, onClose }: { assetId: string; plan?: MaintenancePlan; onClose: () => void }) {
  const record = useRecordMaintenance()
  const [today] = useState(() => vnDate(Date.now()))
  const [title, setTitle] = useState(plan?.name ?? '')
  const [cost, setCost] = useState<WorkCost>({ doneOn: today, laborCost: 0, note: '', parts: [] })

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    record.mutate({
      assetId, planId: plan?.id ?? null, title, doneOn: cost.doneOn, laborCost: cost.laborCost, note: cost.note || null,
      parts: toPartInputs(cost.parts),
    }, { onSuccess: () => { toast.success(`Đã ghi bảo trì ${title}`); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title="Ghi bảo trì" className="max-w-2xl">
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <TextField label="Công việc" required maxLength={200} value={title} disabled={plan != null}
          onChange={(e) => setTitle(e.target.value)} placeholder="Ví dụ: vệ sinh lọc gió" />
        <WorkCostFields value={cost} onChange={setCost} today={today} />
        <FormError message={record.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" busy={record.isPending} disabled={!title.trim()}>Ghi bảo trì</Button>
        </div>
      </form>
    </Dialog>
  )
}
