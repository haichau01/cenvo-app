import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { PayrollMonth, Payslip } from '@/lib/api/types'
import { formatDateTime } from '@/lib/format'
import { monthTitle } from '@/lib/month'
import { useCancelPayroll, useLockPayroll, usePayPayslip } from '../api/payroll'
import { payslipStatus } from '../lib/payroll'
import { PayslipDetail } from './PayslipDetail'

export function LockDialog({ month, onClose }: { month: PayrollMonth; onClose: () => void }) {
  const lock = useLockPayroll()
  const flagged = month.payslips.filter((s) => s.warnings.length > 0).length

  function handleLock() {
    lock.mutate(month.month, { onSuccess: () => { toast.success(`Đã chốt lương ${monthTitle(month.month).toLowerCase()}`); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title={`Chốt lương ${monthTitle(month.month).toLowerCase()}`} footer={<>
      <Button variant="secondary" onClick={onClose}>Để sau</Button>
      <Button busy={lock.isPending} onClick={handleLock}>Chốt lương</Button>
    </>}>
      <div className="flex flex-col gap-3">
        <p>{month.payslips.length} người, tổng thực lĩnh <Money value={month.totalNet} className="font-semibold" />.</p>
        <p className="text-ink-muted">
          Sau khi chốt, số liệu được giữ nguyên. Thưởng, phạt, chấm công và ngày lễ của tháng này sẽ không sửa được nữa.
        </p>
        {flagged > 0 && (
          <p className="rounded-(--radius-control) border-l-4 border-lane bg-concrete px-3 py-2">
            {flagged} người còn việc cần xem lại (chấm công chờ duyệt, quên chấm ra, tăng ca chưa duyệt…). Vẫn chốt được.
          </p>
        )}
        <FormError message={lock.error?.message} />
      </div>
    </Dialog>
  )
}

export function CancelLockDialog({ month, onClose }: { month: PayrollMonth; onClose: () => void }) {
  const cancel = useCancelPayroll()
  const [reason, setReason] = useState('')

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    cancel.mutate({ id: month.payrollId!, reason }, { onSuccess: () => { toast.success('Đã hủy chốt lương'); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title={`Hủy chốt lương ${monthTitle(month.month).toLowerCase()}`}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <p className="text-ink-muted">Bảng đã chốt vẫn được lưu kèm lý do. Tháng này quay về nháp để sửa rồi chốt lại.</p>
        <TextField label="Lý do" required maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)}
          placeholder="Ví dụ: quên duyệt tăng ca ngày 28" />
        <FormError message={cancel.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" variant="danger" busy={cancel.isPending} disabled={!reason.trim()}>Hủy chốt</Button>
        </div>
      </form>
    </Dialog>
  )
}

export function PayslipDialog({ month, slip, onClose }: { month: PayrollMonth; slip: Payslip; onClose: () => void }) {
  const pay = usePayPayslip()
  const status = payslipStatus(slip)

  function handlePay() {
    pay.mutate({ payrollId: month.payrollId!, payslipId: slip.id! }, {
      onSuccess: () => { toast.success(`Đã trả lương cho ${slip.employeeName}`); onClose() },
    })
  }

  return (
    <Dialog open onClose={onClose} title={`${slip.employeeName} · ${monthTitle(month.month)}`} className="max-w-xl"
      footer={month.isLocked && !slip.paidAt && <Button busy={pay.isPending} onClick={handlePay}>Đã trả lương</Button>}>
      <div className="flex flex-col gap-4">
        <div className="flex flex-wrap items-center gap-2 text-ink-muted">
          {slip.position}
          {month.isLocked && <StatusPill label={status.label} tone={status.tone} />}
          {slip.paidAt && <span className="text-caption">{formatDateTime(slip.paidAt)} · {slip.paidByName}</span>}
        </div>
        {slip.warnings.length > 0 && (
          <ul className="rounded-(--radius-control) border-l-4 border-lane bg-concrete px-3 py-2">
            {slip.warnings.map((w) => <li key={w}>{w}</li>)}
          </ul>
        )}
        <PayslipDetail slip={slip} />
        <FormError message={pay.error?.message} />
      </div>
    </Dialog>
  )
}
