import type { PillTone } from '@/components/cenvo/StatusPill'
import type { AssetStatus, MaintenanceDue, RunSource, WorkKind, WorkStatus } from '@/lib/api/types'

interface Label { label: string; tone: PillTone }

export const ASSET_STATUS: Record<AssetStatus, Label> = {
  InUse: { label: 'Đang dùng', tone: 'go' },
  Broken: { label: 'Đang hỏng', tone: 'stop' },
  Retired: { label: 'Đã thanh lý', tone: 'muted' },
}

export const WORK_STATUS: Record<WorkStatus, Label> = {
  Reported: { label: 'Mới báo', tone: 'lane' },
  InProgress: { label: 'Đang sửa', tone: 'lane' },
  Done: { label: 'Hoàn tất', tone: 'go' },
  Cancelled: { label: 'Đã hủy', tone: 'muted' },
}

export const DUE_STATUS: Record<MaintenanceDue, Label> = {
  Ok: { label: 'Chưa đến hạn', tone: 'go' },
  DueSoon: { label: 'Sắp đến hạn', tone: 'lane' },
  Overdue: { label: 'Quá hạn', tone: 'stop' },
}

export const WORK_KIND: Record<WorkKind, string> = { Maintenance: 'Bảo trì', Repair: 'Sửa chữa' }

export const RUN_SOURCE: Record<RunSource, string> = {
  Wash: 'Rửa xe',
  WashCancelled: 'Hủy phiếu rửa',
  Manual: 'Đọc đồng hồ',
}

/** Run hours: one decimal, Vietnamese separators ("1.250,5 giờ"). */
export function formatHours(hours: number): string {
  return `${new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 }).format(hours)} giờ`
}

/** Human summary of when a plan is due: whichever interval comes first, in the words managers use. */
export function dueText(daysLeft: number | null | undefined, runHoursLeft: number | null | undefined): string {
  const parts: string[] = []
  if (daysLeft != null) parts.push(daysLeft < 0 ? `quá ${-daysLeft} ngày` : daysLeft === 0 ? 'hôm nay' : `còn ${daysLeft} ngày`)
  if (runHoursLeft != null) parts.push(runHoursLeft < 0 ? `quá ${formatHours(-runHoursLeft)}` : `còn ${formatHours(runHoursLeft)}`)
  const text = parts.join(' hoặc ')
  return text.charAt(0).toUpperCase() + text.slice(1)
}

/** "Mỗi 30 ngày hoặc 500 giờ chạy". */
export function intervalText(days: number | null | undefined, runHours: number | null | undefined): string {
  const parts = [days != null && `${days} ngày`, runHours != null && `${runHours} giờ chạy`].filter(Boolean)
  return `Mỗi ${parts.join(' hoặc ')}`
}
