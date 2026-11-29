import { useState } from 'react'
import { PhoneShell } from '@/components/cenvo/PhoneShell'
import { FormError } from '@/components/ui/FormError'
import { vnDate } from '@/lib/format'
import { useMyRequests, useOpenShifts } from '../api/requests'
import { AvailabilityList } from '../components/AvailabilityList'
import { IncomingSwaps, MyRequestList, OpenShifts } from '../components/MyRequestLists'
import { leaveDuration } from '../lib/requests'

/** Staff on their phone: swaps sent to them, short shifts to claim, their own requests, leave left, availability. */
export function MyRequestsPage() {
  const [today] = useState(() => vnDate(Date.now()))
  const mine = useMyRequests()
  const open = useOpenShifts()
  const balance = mine.data?.leaveBalance

  return (
    <PhoneShell>
      <div>
        <h1 className="font-display text-screen font-semibold">Ca & nghỉ phép</h1>
        <p className="text-ink-muted">Xin nghỉ hay đổi ca: bấm vào ca trong Lịch của tôi.</p>
      </div>
      {balance && (
        <div className="rounded-(--radius-panel) bg-surface px-4 py-3">
          <p className="text-caption text-ink-muted">Phép năm {balance.year} còn lại</p>
          <p className="font-display text-block font-semibold tabular-nums">{leaveDuration(balance.leftMinutes)}</p>
          <p className="text-caption text-ink-muted">
            Được {leaveDuration(balance.entitledMinutes)} · đã dùng {leaveDuration(balance.usedMinutes)}
            {balance.pendingMinutes > 0 && ` · đang chờ duyệt ${leaveDuration(balance.pendingMinutes)}`}
          </p>
        </div>
      )}
      <FormError message={mine.error?.message ?? open.error?.message} />
      {mine.isPending && <div className="h-64 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {mine.data && <IncomingSwaps swaps={mine.data.swapsIn} />}
      {open.data && <OpenShifts shifts={open.data} />}
      {mine.data && <MyRequestList data={mine.data} />}
      {mine.data && <AvailabilityList today={today} entries={mine.data.availability} />}
    </PhoneShell>
  )
}
