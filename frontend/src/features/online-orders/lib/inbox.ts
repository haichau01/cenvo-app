import type { OnlineOrder, OrderStage } from '@/lib/api/types'

export const STAGE_LABEL: Record<OrderStage, string> = {
  AwaitingTransfer: 'Chờ xác nhận tiền',
  AwaitingConfirmation: 'Chờ nhận đơn',
  Preparing: 'Đang pha',
  Ready: 'Đã xong, chờ khách',
  Collected: 'Khách đã lấy',
  Rejected: 'Đã từ chối',
  Cancelled: 'Đã hủy',
}

export interface InboxSections {
  /** The cashier must act now: check a transfer or accept the order. */
  toAct: OnlineOrder[]
  /** Turned-down transfer orders whose money has not gone back yet. */
  refunds: OnlineOrder[]
  /** Everything else from today, for reference. */
  rest: OnlineOrder[]
}

/** Splits the inbox (newest first from the server); the oldest waiting order goes on top, it has waited longest. */
export function sortInbox(orders: readonly OnlineOrder[]): InboxSections {
  const toAct = orders.filter((o) => o.status === 'AwaitingTransfer' || o.status === 'Pending').reverse()
  const refunds = orders.filter((o) => o.refundDue && !o.refundedAt)
  const rest = orders.filter((o) => !toAct.includes(o) && !refunds.includes(o))
  return { toAct, refunds, rest }
}
