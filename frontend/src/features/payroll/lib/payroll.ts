import type { PillTone } from '@/components/cenvo/StatusPill'
import type { PayrollMonth, Payslip, PayslipEntryKind } from '@/lib/api/types'
import { formatDuration, formatQuantity, formatVnd } from '@/lib/format'

export interface PayLine {
  label: string
  /** Signed: what it adds to (or takes off) the net pay. */
  amount: number
  note?: string
}

/** How the net pay is made up, in payslip order. Lines that are zero are left out (the base salary always shows). */
export function payLines(s: Payslip): PayLine[] {
  const overtime = s.overtimeMinutes + s.holidayOvertimeMinutes
  const lines: (PayLine | false)[] = [
    { label: 'Lương cứng', amount: s.basePay, note: `${formatVnd(s.monthlySalary)} × ${formatQuantity(s.paidDays)}/${s.daysInMonth} ngày` },
    s.allowancePay !== 0 && { label: 'Phụ cấp', amount: s.allowancePay, note: `${formatVnd(s.allowance)} × ${formatQuantity(s.paidDays)}/${s.daysInMonth} ngày` },
    s.overtimePay !== 0 && { label: 'Tăng ca', amount: s.overtimePay, note: `${formatDuration(overtime)} đã duyệt${s.holidayOvertimeMinutes > 0 ? ', có ngày lễ' : ''}` },
    s.commission !== 0 && { label: 'Hoa hồng rửa xe', amount: s.commission, note: `${s.commissionTickets} lượt rửa` },
    s.commissionReversal !== 0 && { label: 'Điều chỉnh hoa hồng', amount: -s.commissionReversal, note: 'Phiếu rửa đã tính lương rồi bị hủy' },
    s.bonus !== 0 && { label: 'Thưởng', amount: s.bonus },
    s.penalty !== 0 && { label: 'Phạt', amount: -s.penalty },
    s.advance !== 0 && { label: 'Tạm ứng', amount: -s.advance },
  ]
  return lines.filter((line): line is PayLine => line !== false)
}

const ENTRY_KINDS: Record<PayslipEntryKind, { label: string; sign: 1 | -1 }> = {
  Advance: { label: 'Tạm ứng', sign: -1 },
  Bonus: { label: 'Thưởng', sign: 1 },
  Penalty: { label: 'Phạt', sign: -1 },
  CommissionReversal: { label: 'Điều chỉnh hoa hồng', sign: -1 },
}

export const entryLabel = (kind: PayslipEntryKind) => ENTRY_KINDS[kind].label
export const entrySign = (kind: PayslipEntryKind) => ENTRY_KINDS[kind].sign

export interface Status { label: string; tone: PillTone }

/** Draft → locked (waiting to be paid) → everyone paid. */
export function monthStatus(m: Pick<PayrollMonth, 'isLocked' | 'paidCount' | 'payslips'>): Status {
  if (!m.isLocked) return { label: 'Nháp', tone: 'muted' }
  if (m.paidCount >= m.payslips.length) return { label: 'Đã trả hết', tone: 'go' }
  return { label: 'Đã chốt, chưa trả hết', tone: 'lane' }
}

export const payslipStatus = (s: Pick<Payslip, 'paidAt'>): Status =>
  s.paidAt ? { label: 'Đã trả', tone: 'go' } : { label: 'Chưa trả', tone: 'muted' }
