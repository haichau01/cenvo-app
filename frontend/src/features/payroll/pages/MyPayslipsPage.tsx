import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { PhoneShell } from '@/components/cenvo/PhoneShell'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import type { MyPayslip } from '@/lib/api/types'
import { vnDate } from '@/lib/format'
import { monthTitle } from '@/lib/month'
import { useMyPayslips } from '../api/payroll'
import { PayslipDetail } from '../components/PayslipDetail'
import { payslipStatus } from '../lib/payroll'

/** Every staff member, on their phone: their payslips of locked months, newest first. */
export function MyPayslipsPage() {
  const [thisYear] = useState(() => Number(vnDate(Date.now()).slice(0, 4)))
  const [year, setYear] = useState(thisYear)
  const mine = useMyPayslips(year)

  return (
    <PhoneShell>
      <div>
        <h1 className="font-display text-screen font-semibold">Lương của tôi</h1>
        <p className="text-ink-muted">Phiếu lương hiện ở đây khi chủ quán chốt lương tháng.</p>
      </div>
      <div className="flex items-center justify-between">
        <Button variant="ghost" onClick={() => setYear(year - 1)}>Năm trước</Button>
        <p className="font-display text-block font-semibold">Năm {year}</p>
        <Button variant="ghost" disabled={year >= thisYear} onClick={() => setYear(year + 1)}>Năm sau</Button>
      </div>
      <FormError message={mine.error?.message} />
      {mine.isPending && <div className="h-48 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {mine.data?.length === 0 && (
        <p className="rounded-(--radius-panel) bg-surface p-4 text-ink-muted">Năm {year} chưa có phiếu lương nào được chốt.</p>
      )}
      {mine.data?.map((item, index) => <PayslipCard key={item.month} item={item} defaultOpen={index === 0} />)}
    </PhoneShell>
  )
}

function PayslipCard({ item, defaultOpen }: { item: MyPayslip; defaultOpen: boolean }) {
  const status = payslipStatus(item.payslip)
  return (
    <details open={defaultOpen} className="group rounded-(--radius-panel) bg-surface">
      <summary className="flex min-h-14 cursor-pointer list-none items-center justify-between gap-3 px-4 py-3
        focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-foam">
        <div>
          <p className="font-display text-block font-semibold">{monthTitle(item.month)}</p>
          <StatusPill label={status.label} tone={status.tone} />
        </div>
        <Money value={item.payslip.netPay} className="font-display text-block font-semibold" />
      </summary>
      <div className="border-t border-line px-4 py-3">
        <PayslipDetail slip={item.payslip} />
      </div>
    </details>
  )
}
