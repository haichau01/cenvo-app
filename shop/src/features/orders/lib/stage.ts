import type { OrderStage } from '@/lib/api/types'

type StageText = { title: string; next: string }

/** What the customer reads at each stage: a short title and what happens next. */
export const STAGE_TEXT: Record<OrderStage, StageText> = {
  AwaitingTransfer: { title: 'Chờ bạn chuyển khoản', next: 'Quét mã bên dưới. Quán thấy tiền là pha ngay.' },
  AwaitingConfirmation: { title: 'Đã gửi đơn', next: 'Quán đang xem đơn của bạn.' },
  Preparing: { title: 'Đang pha', next: 'Món sẽ xong trong ít phút.' },
  Ready: { title: 'Món đã xong', next: 'Mời bạn đến quầy lấy món, đọc mã đơn cho thu ngân.' },
  Collected: { title: 'Bạn đã lấy món', next: 'Cảm ơn bạn, hẹn gặp lại.' },
  Rejected: { title: 'Quán không nhận được đơn này', next: '' },
  Cancelled: { title: 'Đơn đã hủy', next: '' },
}

/** At a table the staff bring the drinks over, and the bill is paid at the counter. */
const AT_TABLE: Partial<Record<OrderStage, StageText>> = {
  AwaitingConfirmation: { title: 'Đã gửi món', next: 'Nhân viên đang xác nhận món bạn gọi.' },
  Ready: { title: 'Món đã xong', next: 'Nhân viên sẽ mang ra bàn cho bạn.' },
  Collected: { title: 'Đã phục vụ', next: 'Chúc bạn ngon miệng. Thanh toán tại quầy khi ra về.' },
}

export function stageText(stage: OrderStage, atTable: boolean): StageText {
  return (atTable && AT_TABLE[stage]) || STAGE_TEXT[stage]
}

/** Progress steps shown as a simple timeline (rejected/cancelled orders show no timeline). */
export const TIMELINE: OrderStage[] = ['AwaitingConfirmation', 'Preparing', 'Ready', 'Collected']

/** Index of the stage on the timeline; a transfer still to be paid counts as the first step. */
export function timelineStep(stage: OrderStage): number {
  if (stage === 'AwaitingTransfer') return 0
  return TIMELINE.indexOf(stage)
}
