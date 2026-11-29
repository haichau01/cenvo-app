import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { MyShift } from '@/lib/api/types'
import { useProposeSwap, useRequestLeave, useSwapCandidates } from '../api/requests'
import { dayLabel, shiftHours } from '../lib/week'

const shiftTitle = (s: Pick<MyShift, 'date' | 'shiftName' | 'startTime' | 'endTime'>) =>
  `${s.shiftName} ${shiftHours(s.startTime, s.endTime)} · ${dayLabel(s.date).weekday} ${dayLabel(s.date).date}`

export function LeaveDialog({ shift, onClose }: { shift: MyShift; onClose: () => void }) {
  const request = useRequestLeave()
  const [reason, setReason] = useState('')

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    request.mutate({ assignmentIds: [shift.id], reason }, { onSuccess: () => { toast.success('Đã gửi đơn nghỉ'); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title="Xin nghỉ ca">
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <p className="font-semibold">{shiftTitle(shift)}</p>
        <p className="text-ink-muted">Được duyệt thì ca này được trừ vào phép năm (có lương). Hết phép thì thành nghỉ không lương.</p>
        <TextField label="Lý do" required maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)}
          placeholder="Ví dụ: đi khám bệnh" />
        <FormError message={request.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" busy={request.isPending} disabled={!reason.trim()}>Gửi đơn nghỉ</Button>
        </div>
      </form>
    </Dialog>
  )
}

const GIVE_AWAY = ''

export function SwapDialog({ shift, onClose }: { shift: MyShift; onClose: () => void }) {
  const candidates = useSwapCandidates(shift.id)
  const propose = useProposeSwap()
  const [colleagueId, setColleagueId] = useState('')
  const [theirShiftId, setTheirShiftId] = useState(GIVE_AWAY)
  const [note, setNote] = useState('')
  const colleague = candidates.data?.find((c) => c.userId === colleagueId)

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    propose.mutate({ assignmentId: shift.id, toEmployeeId: colleagueId, toAssignmentId: theirShiftId || null, note }, {
      onSuccess: () => { toast.success(`Đã gửi đề nghị cho ${colleague?.fullName}`); onClose() },
    })
  }

  return (
    <Dialog open onClose={onClose} title="Đổi ca">
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <p className="font-semibold">{shiftTitle(shift)}</p>
        <SelectField label="Đổi với" required value={colleagueId} placeholder="Chọn đồng nghiệp"
          onChange={(value) => { setColleagueId(value); setTheirShiftId(GIVE_AWAY) }}
          options={(candidates.data ?? []).map((c) => ({ value: c.userId, label: c.fullName }))} />
        {colleague && (
          <SelectField label="Nhận lại ca của họ" value={theirShiftId} onChange={setTheirShiftId}
            options={[{ value: GIVE_AWAY, label: 'Không, chỉ nhường ca' },
              ...colleague.shifts.map((s) => ({ value: s.assignmentId, label: shiftTitle(s) }))]} />
        )}
        <TextField label="Lời nhắn" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
        <p className="text-caption text-ink-muted">Đồng nghiệp đồng ý rồi quản lý duyệt thì lịch mới đổi.</p>
        <FormError message={propose.error?.message ?? candidates.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" busy={propose.isPending} disabled={!colleagueId}>Gửi đề nghị</Button>
        </div>
      </form>
    </Dialog>
  )
}
