import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { toast } from '@/components/ui/toastStore'
import type { LeaveRequest, MyRequests, OpenShift, ShiftSwap } from '@/lib/api/types'
import { useAnswerRequest, useClaimShift } from '../api/requests'
import { isSwapOpen, leaveDuration, requestStatus, shiftWhen as when, swapStatus } from '../lib/requests'
import { shiftHours } from '../lib/week'

export function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-display text-block font-semibold">{title}</h2>
      {children}
    </section>
  )
}

const card = 'flex items-start justify-between gap-3 rounded-(--radius-panel) bg-surface px-4 py-3'

/** Swaps colleagues sent me: accept or decline (the manager decides afterwards). */
export function IncomingSwaps({ swaps }: { swaps: ShiftSwap[] }) {
  const answer = useAnswerRequest()
  const waiting = swaps.filter((s) => s.status === 'AwaitingPeer')
  if (waiting.length === 0) return null
  return (
    <Section title="Đồng nghiệp muốn đổi ca">
      {waiting.map((s) => (
        <article key={s.id} className={`${card} flex-col border-l-4 border-lane`}>
          <p><span className="font-semibold">{s.fromEmployeeName}</span> nhường bạn ca {when(s.date, s.shiftName)}
            {s.toShiftName && s.toDate && <> và nhận ca {when(s.toDate, s.toShiftName)} của bạn</>}.</p>
          {s.note && <p className="text-ink-muted">“{s.note}”</p>}
          <div className="flex gap-2">
            <Button busy={answer.isPending} onClick={() => answer.mutate({ kind: 'swaps', id: s.id, action: 'accept' },
              { onSuccess: () => toast.success('Đã đồng ý — chờ quản lý duyệt') })}>Đồng ý</Button>
            <Button variant="secondary" onClick={() => answer.mutate({ kind: 'swaps', id: s.id, action: 'decline' })}>Từ chối</Button>
          </div>
        </article>
      ))}
    </Section>
  )
}

export function OpenShifts({ shifts }: { shifts: OpenShift[] }) {
  const claim = useClaimShift()
  return (
    <Section title="Ca đang thiếu người">
      {shifts.length === 0 && <p className={`${card} text-ink-muted`}>Hai tuần tới chưa có ca nào thiếu người ở bộ phận của bạn.</p>}
      {shifts.map((s) => (
        <article key={`${s.date}-${s.shiftTemplateId}`} className={card}>
          <div>
            <p className="font-semibold">{when(s.date, s.shiftName)}</p>
            <p className="text-caption tabular-nums text-ink-muted">{shiftHours(s.startTime, s.endTime)} · thiếu {s.missing} người</p>
          </div>
          {s.claimed
            ? <StatusPill label="Đã đăng ký" tone="muted" />
            : <Button variant="secondary" busy={claim.isPending}
                onClick={() => claim.mutate({ shiftTemplateId: s.shiftTemplateId, date: s.date },
                  { onSuccess: () => toast.success('Đã đăng ký — chờ quản lý duyệt') })}>Nhận ca</Button>}
        </article>
      ))}
    </Section>
  )
}

/** Everything I asked for in the last month, newest first, with a way to withdraw what is still open. */
export function MyRequestList({ data }: { data: MyRequests }) {
  const answer = useAnswerRequest()
  const withdraw = (kind: 'claims' | 'swaps' | 'leaves', id: string) => answer.mutate({ kind, id, action: 'withdraw' })
  const rows = [
    ...data.leaves.map((l) => ({ id: l.id, at: l.startsAt, title: `Nghỉ ${when(l.date, l.shiftName)}`,
      detail: leaveDetail(l),
      status: requestStatus(l.status), note: l.reviewNote, onWithdraw: l.status === 'Pending' ? () => withdraw('leaves', l.id) : null })),
    ...data.swapsOut.map((s) => ({ id: s.id, at: s.startsAt, title: `Đổi ca ${when(s.date, s.shiftName)}`,
      detail: `với ${s.toEmployeeName}`, status: swapStatus(s.status), note: s.reviewNote,
      onWithdraw: isSwapOpen(s.status) ? () => withdraw('swaps', s.id) : null })),
    ...data.claims.map((c) => ({ id: c.id, at: c.startsAt, title: `Nhận ca ${when(c.date, c.shiftName)}`, detail: '',
      status: requestStatus(c.status), note: c.reviewNote, onWithdraw: c.status === 'Pending' ? () => withdraw('claims', c.id) : null })),
  ].sort((a, b) => b.at.localeCompare(a.at))

  return (
    <Section title="Yêu cầu của tôi">
      {rows.length === 0 && <p className={`${card} text-ink-muted`}>Chưa có yêu cầu nào. Xin nghỉ hay đổi ca từ Lịch của tôi.</p>}
      {rows.map((r) => (
        <article key={r.id} className={card}>
          <div>
            <p className="font-semibold">{r.title}</p>
            {r.detail && <p className="text-caption text-ink-muted">{r.detail}</p>}
            {r.note && <p className="text-caption text-stop">Lý do: {r.note}</p>}
          </div>
          <div className="flex flex-col items-end gap-1">
            <StatusPill label={r.status.label} tone={r.status.tone} />
            {r.onWithdraw && <Button variant="ghost" onClick={r.onWithdraw}>Rút</Button>}
          </div>
        </article>
      ))}
    </Section>
  )
}

function leaveDetail(leave: LeaveRequest): string {
  if (leave.status !== 'Approved') return leaveDuration(leave.minutes)
  return `${leaveDuration(leave.minutes)} · ${leave.isPaid ? 'có lương' : 'không lương'}`
}
