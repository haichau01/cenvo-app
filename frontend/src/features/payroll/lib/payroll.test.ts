import { describe, expect, it } from 'vitest'
import type { Payslip } from '@/lib/api/types'
import { entryLabel, entrySign, monthStatus, payLines, payslipStatus } from './payroll'

const slip: Payslip = {
  id: null, employeeId: 'e1', employeeName: 'An', department: 'CarWash', position: 'Rửa xe',
  monthlySalary: 6_200_000, allowance: 0, overtimeHourlyRate: 40_000, daysInMonth: 31, paidDays: 2, workDays: 2,
  holidaysWorked: 0, holidaysOff: 0, paidLeaveDays: 0, unpaidLeaveShifts: 0, absentShifts: 0, lateCount: 0, overtimeMinutes: 90, holidayOvertimeMinutes: 0,
  commissionTickets: 3, basePay: 400_000, allowancePay: 0, overtimePay: 60_000, commission: 30_000, commissionReversal: 10_000,
  bonus: 0, penalty: 50_000, advance: 100_000, netPay: 330_000, paidAt: null, paidByName: null, entries: [], warnings: [],
}

describe('payLines', () => {
  it('lists only what is on the payslip, with signs that add up to the net pay', () => {
    const lines = payLines(slip)
    expect(lines.map((l) => l.label)).toEqual(['Lương cứng', 'Tăng ca', 'Hoa hồng rửa xe', 'Điều chỉnh hoa hồng', 'Phạt', 'Tạm ứng'])
    expect(lines.reduce((sum, l) => sum + l.amount, 0)).toBe(slip.netPay)
    expect(lines[0].note).toContain('2/31 ngày')
    expect(lines[1].note).toBe('1 giờ 30 phút đã duyệt')
  })

  it('always shows the base salary, even at zero', () => {
    expect(payLines({ ...slip, overtimePay: 0, commission: 0, commissionReversal: 0, penalty: 0, advance: 0, basePay: 0 }))
      .toHaveLength(1)
  })
})

describe('statuses', () => {
  it('follows draft, locked and paid', () => {
    expect(monthStatus({ isLocked: false, paidCount: 0, payslips: [slip] }).label).toBe('Nháp')
    expect(monthStatus({ isLocked: true, paidCount: 0, payslips: [slip] }).tone).toBe('lane')
    expect(monthStatus({ isLocked: true, paidCount: 1, payslips: [slip] }).tone).toBe('go')
    expect(payslipStatus({ paidAt: '2026-11-05T03:00:00Z' }).label).toBe('Đã trả')
  })

  it('names entry kinds and their effect on pay', () => {
    expect(entryLabel('CommissionReversal')).toBe('Điều chỉnh hoa hồng')
    expect(entrySign('Bonus')).toBe(1)
    expect(entrySign('Advance')).toBe(-1)
  })
})
