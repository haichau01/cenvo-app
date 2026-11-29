import { useState } from 'react'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { AssetDetail, MaintenancePlan } from '@/lib/api/types'
import { formatDate } from '@/lib/format'
import { useSavePlan } from '../api/assets'
import { DUE_STATUS, dueText, intervalText } from '../lib/labels'
import { MaintenanceDialog } from './MaintenanceDialog'

/** Periodic maintenance plans: due by days or run hours, whichever first. */
export function PlansSection({ asset }: { asset: AssetDetail }) {
  const [editing, setEditing] = useState<MaintenancePlan | 'new' | null>(null)
  const [recording, setRecording] = useState<MaintenancePlan | 'oneOff' | null>(null)
  const canEdit = asset.status !== 'Retired'

  return (
    <section className="flex flex-col gap-3 rounded-(--radius-panel) bg-surface p-4">
      <div className="flex items-center justify-between gap-3">
        <h2 className="font-display text-block font-semibold">Bảo trì định kỳ</h2>
        {canEdit && (
          <div className="flex gap-2">
            <Button variant="ghost" onClick={() => setRecording('oneOff')}>Ghi bảo trì khác</Button>
            <Button variant="secondary" onClick={() => setEditing('new')}>Thêm hạng mục</Button>
          </div>
        )}
      </div>
      {asset.plans.length === 0 && <p className="text-ink-muted">Chưa có hạng mục. Ví dụ: thay dầu bơm mỗi 500 giờ chạy.</p>}
      <ul className="divide-y divide-line">
        {asset.plans.map((plan) => (
          <li key={plan.id} className={`flex min-h-14 items-center gap-3 py-2 ${plan.isActive ? '' : 'text-ink-muted'}`}>
            <div className="flex-1">
              <p className="font-medium">{plan.name}{!plan.isActive && ' (ngừng áp dụng)'}</p>
              <p className="text-caption text-ink-muted">
                {intervalText(plan.intervalDays, plan.intervalRunHours)}
                {plan.lastDoneOn && ` · lần gần nhất ${formatDate(plan.lastDoneOn)}`}
              </p>
            </div>
            {plan.isActive && <span className="tabular-nums text-ink-muted">{dueText(plan.daysLeft, plan.runHoursLeft)}</span>}
            {plan.isActive && <StatusPill {...DUE_STATUS[plan.status]} />}
            {canEdit && <Button variant="ghost" onClick={() => setEditing(plan)}>Sửa</Button>}
            {canEdit && plan.isActive && <Button variant="secondary" onClick={() => setRecording(plan)}>Ghi đã làm</Button>}
          </li>
        ))}
      </ul>
      {editing && <PlanDialog assetId={asset.id} plan={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
      {recording && (
        <MaintenanceDialog assetId={asset.id} plan={recording === 'oneOff' ? undefined : recording} onClose={() => setRecording(null)} />
      )}
    </section>
  )
}

function PlanDialog({ assetId, plan, onClose }: { assetId: string; plan?: MaintenancePlan; onClose: () => void }) {
  const save = useSavePlan()
  const [name, setName] = useState(plan?.name ?? '')
  const [days, setDays] = useState(plan?.intervalDays?.toString() ?? '')
  const [hours, setHours] = useState(plan?.intervalRunHours?.toString() ?? '')
  const [isActive, setIsActive] = useState(plan?.isActive ?? true)

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    const input = { name, intervalDays: days ? Number(days) : null, intervalRunHours: hours ? Number(hours) : null, isActive }
    save.mutate({ assetId, planId: plan?.id, input }, { onSuccess: () => { toast.success('Đã lưu hạng mục bảo trì'); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title={plan ? `Sửa ${plan.name}` : 'Thêm hạng mục bảo trì'}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <TextField label="Hạng mục" required maxLength={200} value={name} onChange={(e) => setName(e.target.value)}
          placeholder="Thay dầu bơm, vệ sinh béc..." />
        <p className="text-caption text-ink-muted">Nhập một hoặc cả hai chu kỳ; đến chu kỳ nào trước thì nhắc.</p>
        <div className="grid grid-cols-2 gap-4">
          <TextField label="Mỗi (ngày)" type="number" min={1} value={days} onChange={(e) => setDays(e.target.value)} />
          <TextField label="Mỗi (giờ chạy)" type="number" min={1} value={hours} onChange={(e) => setHours(e.target.value)} />
        </div>
        {plan && (
          <label className="flex items-center gap-2">
            <input type="checkbox" checked={isActive} onChange={(e) => setIsActive(e.target.checked)} className="size-5" />
            Đang áp dụng
          </label>
        )}
        <FormError message={save.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" busy={save.isPending} disabled={!name.trim() || (!days && !hours)}>Lưu hạng mục</Button>
        </div>
      </form>
    </Dialog>
  )
}
