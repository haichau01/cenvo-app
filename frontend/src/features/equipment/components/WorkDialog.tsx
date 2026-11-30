import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import type { WorkDetail } from '@/lib/api/types'
import { formatDate, formatQuantity, formatShortDateTime } from '@/lib/format'
import { useWork } from '../api/works'
import { WORK_KIND, WORK_STATUS, formatHours } from '../lib/labels'
import { AssignForm, CancelForm, CompleteForm } from './WorkActions'

type Action = 'assign' | 'complete' | 'cancel' | null

/** One job: what happened, who fixed it, parts and cost; managers move it on from here. */
export function WorkDialog({ id, onClose }: { id: string; onClose: () => void }) {
  const work = useWork(id)
  const [action, setAction] = useState<Action>(null)
  const w = work.data
  const done = () => setAction(null)

  return (
    <Dialog open onClose={onClose} title={w ? `${WORK_KIND[w.kind]} ${w.code}` : 'Phiếu'} className="max-w-2xl">
      <FormError message={work.error?.message} />
      {w && (
        <div className="flex flex-col gap-4">
          <WorkFacts work={w} />
          {action === null && <ActionButtons work={w} onPick={setAction} />}
          {action === 'assign' && <AssignForm work={w} onDone={done} />}
          {action === 'complete' && <CompleteForm work={w} onDone={done} />}
          {action === 'cancel' && <CancelForm work={w} onDone={done} />}
        </div>
      )}
    </Dialog>
  )
}

function ActionButtons({ work, onPick }: { work: WorkDetail; onPick: (action: Action) => void }) {
  const open = work.status === 'Reported' || work.status === 'InProgress'
  if (work.status === 'Cancelled') return null
  return (
    <div className="flex justify-end gap-3 border-t border-line pt-4">
      <Button variant="ghost" onClick={() => onPick('cancel')}>Hủy phiếu</Button>
      {open && <Button variant="secondary" onClick={() => onPick('assign')}>{work.assigneeName ? 'Đổi người sửa' : 'Giao sửa'}</Button>}
      {open && <Button onClick={() => onPick('complete')}>Hoàn tất sửa</Button>}
    </div>
  )
}

function WorkFacts({ work: w }: { work: WorkDetail }) {
  return (
    <>
      <div className="flex flex-wrap items-center gap-3">
        <StatusPill {...WORK_STATUS[w.status]} />
        <span className="font-medium">{w.assetName}</span>
        <span className="text-ink-muted">{w.assetCode}</span>
      </div>
      <div>
        <p className="font-medium">{w.title}{w.stopsMachine && w.kind === 'Repair' && <span className="ml-2 text-stop">· Máy ngừng hoạt động</span>}</p>
        {w.description && <p className="mt-1 text-ink-muted">{w.description}</p>}
        <p className="mt-1 text-caption text-ink-muted">
          {w.reportedByName} · {formatShortDateTime(w.reportedAt)}
          {w.assigneeName && ` · giao ${w.assigneeName}`}
          {w.doneOn && ` · làm ngày ${formatDate(w.doneOn)}`}
          {w.runHoursAtDone != null && ` · lúc ${formatHours(w.runHoursAtDone)}`}
        </p>
      </div>
      {w.parts.length > 0 && (
        <div className="overflow-x-auto"><table className="w-full text-table">
          <tbody className="divide-y divide-line">
            {w.parts.map((p) => (
              <tr key={p.productId} className="h-10">
                <td>{p.productName}</td>
                <td className="text-right tabular-nums">{formatQuantity(p.quantity)}</td>
                <td className="text-right"><Money value={p.amount} /></td>
              </tr>
            ))}
          </tbody>
        </table></div>
      )}
      {w.status === 'Done' && (
        <dl className="grid grid-cols-3 gap-4 max-sm:grid-cols-2 rounded-(--radius-panel) bg-concrete p-3">
          <div><dt className="text-caption text-ink-muted">Tiền công, chi phí ngoài</dt><dd><Money value={w.laborCost} /></dd></div>
          <div><dt className="text-caption text-ink-muted">Phụ tùng từ kho</dt><dd><Money value={w.partsCost} /></dd></div>
          <div><dt className="text-caption text-ink-muted">Tổng chi phí</dt><dd className="font-semibold"><Money value={w.totalCost} /></dd></div>
        </dl>
      )}
      {w.note && <p><span className="text-ink-muted">Ghi chú:</span> {w.note}</p>}
      {w.cancelReason && <p className="text-stop">Đã hủy bởi {w.cancelledByName}: {w.cancelReason}</p>}
    </>
  )
}
