import type { PillTone } from '@/components/cenvo/StatusPill'
import type { CashCategory, CashFund, DocumentStatus, InvoiceStatus, WarrantyStatus } from '@/lib/api/types'

export const FUND: Record<CashFund, string> = { Cash: 'Tiền mặt', Bank: 'Ngân hàng' }

export const FUND_OPTIONS = (Object.keys(FUND) as CashFund[]).map((value) => ({ value, label: FUND[value] }))

export const CASH_CATEGORY: Record<CashCategory, string> = {
  Sale: 'Thu bán hàng',
  DebtCollection: 'Thu nợ',
  Refund: 'Hoàn tiền trả hàng',
  SupplierPayment: 'Trả nhà cung cấp',
  OtherIncome: 'Thu khác',
  OtherExpense: 'Chi khác',
}

export const INVOICE_STATUS: Record<InvoiceStatus, { label: string; tone: PillTone }> = {
  Issued: { label: 'Đã lập', tone: 'go' },
  Cancelled: { label: 'Đã hủy', tone: 'stop' },
}

export const DOC_STATUS: Record<DocumentStatus, { label: string; tone: PillTone }> = {
  Draft: { label: 'Nháp', tone: 'muted' },
  Posted: { label: 'Đã ghi', tone: 'go' },
  Cancelled: { label: 'Đã hủy', tone: 'stop' },
}

export const WARRANTY_STATUS: Record<WarrantyStatus, { label: string; tone: PillTone }> = {
  Received: { label: 'Đang xử lý', tone: 'lane' },
  Ready: { label: 'Chờ khách lấy', tone: 'go' },
  Returned: { label: 'Đã trả khách', tone: 'muted' },
  Cancelled: { label: 'Đã hủy', tone: 'stop' },
}

/** "12 tháng" / "Không bảo hành". */
export function warrantyText(months: number): string {
  return months > 0 ? `${months} tháng` : 'Không bảo hành'
}
