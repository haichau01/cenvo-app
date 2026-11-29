import { useState } from 'react'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { FormError } from '@/components/ui/FormError'
import type { Availability, PendingRequests } from '@/lib/api/types'
import { useSession } from '@/lib/auth/session'
import { vnDate } from '@/lib/format'
import { useBranchAvailability, usePendingRequests } from '../api/requests'
import { ReviewList, type ReviewRow } from '../components/ReviewLists'
import { AVAILABILITY_DAYS, availabilityText, leaveDuration, shiftWhen as when } from '../lib/requests'
import { addDays, dayLabel } from '../lib/week'

/** Branch managers: claims of short shifts, swaps both people agreed on, and leave — plus who said they are free. */
export function RequestsReviewPage() {
  const user = useSession()!.user
  const pending = usePendingRequests()
  const [today] = useState(() => vnDate(Date.now()))
  const availability = useBranchAvailability(addDays(today, 1), addDays(today, AVAILABILITY_DAYS))
  const rows = pending.data ? toRows(pending.data) : null

  return (
    <>
      <PageHeader title="Yêu cầu ca" description="Nhận ca trống, đổi ca (đồng nghiệp đã đồng ý) và nghỉ phép của chi nhánh." />
      {user.branchId == null && <p className="mb-4 text-ink-muted">Đang xem toàn chuỗi — chọn một chi nhánh để duyệt.</p>}
      <FormError message={pending.error?.message ?? availability.error?.message} />
      {pending.isPending && <div className="h-64 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {rows && (
        <div className="grid gap-6 xl:grid-cols-[1fr_22rem]">
          <div className="flex flex-col gap-6">
            <ReviewList title="Nghỉ phép" rows={rows.leaves} empty="Không có đơn nghỉ chờ duyệt." />
            <ReviewList title="Đổi ca" rows={rows.swaps} empty="Không có yêu cầu đổi ca chờ duyệt." />
            <ReviewList title="Nhận ca trống" rows={rows.claims} empty="Không có ai đăng ký ca trống." />
          </div>
          <FreeStaff entries={availability.data ?? []} />
        </div>
      )}
    </>
  )
}

function toRows(data: PendingRequests): Record<'leaves' | 'swaps' | 'claims', ReviewRow[]> {
  return {
    leaves: data.leaves.map((l) => ({
      kind: 'leaves', id: l.id, who: l.employeeName, what: `nghỉ ${when(l.date, l.shiftName)} (${leaveDuration(l.minutes)})`,
      detail: `${l.reason} · phép còn ${leaveDuration(l.paidMinutesLeft ?? 0)}${(l.paidMinutesLeft ?? 0) < l.minutes ? ' — sẽ là nghỉ không lương' : ''}`,
    })),
    swaps: data.swaps.map((s) => ({
      kind: 'swaps', id: s.id, who: `${s.fromEmployeeName} → ${s.toEmployeeName}`, what: `ca ${when(s.date, s.shiftName)}`,
      detail: [s.toShiftName && s.toDate && `đổi lấy ca ${when(s.toDate, s.toShiftName)}`, s.note].filter(Boolean).join(' · ') || undefined,
    })),
    claims: data.claims.map((c) => ({ kind: 'claims', id: c.id, who: c.employeeName, what: `nhận ca ${when(c.date, c.shiftName)}` })),
  }
}

function FreeStaff({ entries }: { entries: Availability[] }) {
  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-display text-block font-semibold">Ai rảnh 2 tuần tới</h2>
      {entries.length === 0 && <p className="rounded-(--radius-panel) bg-surface px-4 py-3 text-ink-muted">Chưa ai báo lịch rảnh.</p>}
      {entries.length > 0 && (
        <ul className="divide-y divide-line rounded-(--radius-panel) bg-surface text-table">
          {entries.map((e) => (
            <li key={`${e.employeeId}-${e.date}`} className="flex justify-between gap-3 px-4 py-2">
              <span><span className="tabular-nums">{dayLabel(e.date).weekday} {dayLabel(e.date).date}</span> · {e.employeeName}</span>
              <span className="text-ink-muted">{availabilityText(e)}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
