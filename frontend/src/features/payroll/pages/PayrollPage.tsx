import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { toast } from '@/components/ui/toastStore'
import type { PayrollMonth, Payslip } from '@/lib/api/types'
import { formatDateTime, formatVnd, vnDate } from '@/lib/format'
import { monthTitle, shiftMonth } from '@/lib/month'
import { usePayAll, usePayrollMonth } from '../api/payroll'
import { CancelLockDialog, LockDialog, PayslipDialog } from '../components/PayrollDialogs'
import { PayrollTable } from '../components/PayrollTable'
import { monthStatus } from '../lib/payroll'

type Open = { kind: 'lock' } | { kind: 'cancel' } | { kind: 'slip'; slip: Payslip } | null

/** Owner only: the whole chain's payroll for a month — draft worked out live, then locked, then paid. */
export function PayrollPage() {
  const [thisMonth] = useState(() => shiftMonth(vnDate(Date.now()), 0))
  const [month, setMonth] = useState(() => shiftMonth(thisMonth, -1)) // usually last month is the one to pay
  const payroll = usePayrollMonth(month)
  const [open, setOpen] = useState<Open>(null)
  const data = payroll.data

  return (
    <>
      <PageHeader title="Bảng lương" description="Toàn chuỗi, theo tháng. Lương và phụ cấp chia theo ngày công thực tế của tháng."
        actions={data && <Actions month={data} onLock={() => setOpen({ kind: 'lock' })} onCancel={() => setOpen({ kind: 'cancel' })} />} />
      <div className="mb-4 flex flex-wrap items-center gap-x-6 gap-y-3">
        <div className="flex items-center gap-1 max-sm:w-full">
          <Button variant="ghost" onClick={() => setMonth(shiftMonth(month, -1))}>Tháng trước</Button>
          <p className="w-36 text-center font-display max-sm:w-auto max-sm:flex-1 text-block font-semibold">{monthTitle(month)}</p>
          <Button variant="ghost" disabled={month >= thisMonth} onClick={() => setMonth(shiftMonth(month, 1))}>Tháng sau</Button>
        </div>
        {data && <Summary month={data} />}
      </div>
      <FormError message={payroll.error?.message} />
      {payroll.isPending && <div className="h-96 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {data && data.payslips.length === 0 && <EmptyState title="Tháng này chưa có ai để tính lương"
        description="Lương được tính từ hồ sơ nhân sự (mức lương), chấm công, hoa hồng rửa xe và thưởng, phạt, tạm ứng." />}
      {data && data.payslips.length > 0 && <PayrollTable month={data} onOpen={(slip) => setOpen({ kind: 'slip', slip })} />}
      {data && open?.kind === 'lock' && <LockDialog month={data} onClose={() => setOpen(null)} />}
      {data && open?.kind === 'cancel' && <CancelLockDialog month={data} onClose={() => setOpen(null)} />}
      {data && open?.kind === 'slip' && <PayslipDialog month={data} slip={open.slip} onClose={() => setOpen(null)} />}
    </>
  )
}

function Summary({ month }: { month: PayrollMonth }) {
  const status = monthStatus(month)
  return (
    <div className="flex flex-wrap items-center gap-x-6 gap-y-2">
      <StatusPill label={status.label} tone={status.tone} />
      {month.isLocked && month.lockedAt && (
        <span className="text-caption text-ink-muted">Chốt {formatDateTime(month.lockedAt)} · {month.lockedByName}</span>
      )}
      {month.isLocked && <span className="tabular-nums">Đã trả {month.paidCount}/{month.payslips.length}</span>}
      {!month.isLocked && month.lockBlockedReason && <span className="text-ink-muted">{month.lockBlockedReason}</span>}
    </div>
  )
}

function Actions({ month, onLock, onCancel }: { month: PayrollMonth; onLock: () => void; onCancel: () => void }) {
  const payAll = usePayAll()
  const unpaid = month.payslips.length - month.paidCount

  function handlePayAll() {
    payAll.mutate(month.payrollId!, { onSuccess: (count) => toast.success(`Đã ghi trả lương cho ${count} người`) })
  }

  if (!month.isLocked) {
    return <Button disabled={month.lockBlockedReason != null || month.payslips.length === 0} onClick={onLock}>Chốt lương</Button>
  }
  return (
    <>
      {month.canCancel && <Button variant="secondary" onClick={onCancel}>Hủy chốt</Button>}
      {unpaid > 0 && (
        <Button busy={payAll.isPending} onClick={handlePayAll}>
          Trả tất cả · {formatVnd(month.payslips.filter((s) => !s.paidAt).reduce((sum, s) => sum + s.netPay, 0))}
        </Button>
      )}
    </>
  )
}
