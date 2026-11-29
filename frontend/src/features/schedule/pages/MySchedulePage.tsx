import { useState } from 'react'
import { Link } from 'react-router'
import { PhoneShell } from '@/components/cenvo/PhoneShell'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import type { MyShift } from '@/lib/api/types'
import { useSession } from '@/lib/auth/session'
import { vnDate } from '@/lib/format'
import { useMySchedule } from '../api/schedule'
import { LeaveDialog, SwapDialog } from '../components/RequestDialogs'
import { addDays, dayLabel, shiftHours, weekDays, weekStartOf } from '../lib/week'

type Action = { kind: 'leave' | 'swap'; shift: MyShift } | null

/** Every staff member, on their phone: their shifts this week and next, in every branch. One column, day by day. */
export function MySchedulePage() {
  const user = useSession()!.user
  const [today] = useState(() => vnDate(Date.now()))
  const monday = weekStartOf(today)
  const days = [...weekDays(monday), ...weekDays(addDays(monday, 7))]
  const shifts = useMySchedule(days[0], days[13])
  const [action, setAction] = useState<Action>(null)

  return (
    <PhoneShell>
      <div>
        <h1 className="font-display text-screen font-semibold">Lịch của tôi</h1>
        <p className="text-ink-muted">{user.fullName} · tuần này và tuần sau</p>
      </div>
      <Link to="/yeu-cau-ca" className="flex min-h-12 items-center justify-between rounded-(--radius-panel) bg-surface px-4 font-medium
        focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-foam">
        Ca trống, đổi ca, nghỉ phép, lịch rảnh
        <span aria-hidden className="text-ink-muted">›</span>
      </Link>
      <FormError message={shifts.error?.message} />
      {shifts.isPending && <div className="h-96 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {shifts.data && (
        <ol className="flex flex-col gap-2">
          {days.map((day) => (
            <Day key={day} day={day} today={today} shifts={shifts.data.filter((s) => s.date === day)}
              onLeave={(shift) => setAction({ kind: 'leave', shift })} onSwap={(shift) => setAction({ kind: 'swap', shift })} />
          ))}
        </ol>
      )}
      {action?.kind === 'leave' && <LeaveDialog shift={action.shift} onClose={() => setAction(null)} />}
      {action?.kind === 'swap' && <SwapDialog shift={action.shift} onClose={() => setAction(null)} />}
    </PhoneShell>
  )
}

interface DayProps {
  day: string
  today: string
  shifts: MyShift[]
  onLeave: (shift: MyShift) => void
  onSwap: (shift: MyShift) => void
}

function Day({ day, today, shifts, onLeave, onSwap }: DayProps) {
  const label = dayLabel(day)
  const isToday = day === today
  return (
    <li className={`flex gap-4 rounded-(--radius-panel) bg-surface px-4 py-3 ${day < today ? 'opacity-60' : ''}
      ${isToday ? 'border-l-4 border-foam' : ''}`}>
      <div className="w-14 shrink-0">
        <p className="font-display text-block font-semibold">{label.weekday}</p>
        <p className="text-caption tabular-nums text-ink-muted">{isToday ? 'Hôm nay' : label.date}</p>
      </div>
      {shifts.length === 0 && <p className="self-center text-ink-muted">Nghỉ</p>}
      {shifts.length > 0 && (
        <ul className="flex flex-1 flex-col gap-2">
          {shifts.map((s) => (
            <li key={s.id}>
              <p className="font-semibold">{s.shiftName} <span className="tabular-nums">{shiftHours(s.startTime, s.endTime)}</span></p>
              <p className="text-caption text-ink-muted">{s.branchName}</p>
              {day > today && (
                <div className="mt-1 flex gap-2">
                  <Button variant="secondary" onClick={() => onLeave(s)}>Xin nghỉ</Button>
                  <Button variant="secondary" onClick={() => onSwap(s)}>Đổi ca</Button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}
