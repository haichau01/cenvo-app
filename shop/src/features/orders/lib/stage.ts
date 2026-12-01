import type { OrderStage } from '@/lib/api/types'

/** What the customer reads at each stage: a short title and what happens next. */
export const STAGE_TEXT: Record<OrderStage, { title: string; next: string }> = {
  AwaitingTransfer: { title: 'Chờ bạn chuyển khoản', next: 'Quét mã bên dưới. Quán thấy tiền là pha ngay.' },
  AwaitingConfirmation: { title: 'Đã gửi đơn', next: 'Quán đang xem đơn của bạn.' },
  Preparing: { title: 'Đang pha', next: 'Món sẽ xong trong ít phút.' },
  Ready: { title: 'Món đã xong', next: 'Mời bạn đến quầy lấy món, đọc mã đơn cho thu ngân.' },
  Collected: { title: 'Bạn đã lấy món', next: 'Cảm ơn bạn, hẹn gặp lại.' },
  Rejected: { title: 'Quán không nhận được đơn này', next: '' },
  Cancelled: { title: 'Đơn đã hủy', next: '' },
}

/** Progress steps shown as a simple timeline (rejected/cancelled orders show no timeline). */
export const TIMELINE: OrderStage[] = ['AwaitingConfirmation', 'Preparing', 'Ready', 'Collected']

/** Index of the stage on the timeline; a transfer still to be paid counts as the first step. */
export function timelineStep(stage: OrderStage): number {
  if (stage === 'AwaitingTransfer') return 0
  return TIMELINE.indexOf(stage)
}
