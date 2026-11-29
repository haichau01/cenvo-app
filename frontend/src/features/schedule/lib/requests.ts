import type { PillTone } from '@/components/cenvo/StatusPill'
import type { Availability, RequestStatus, SwapStatus } from '@/lib/api/types'
import { dayLabel, timeLabel } from './week'

export interface Status { label: string; tone: PillTone }

const REQUEST: Record<RequestStatus, Status> = {
  Pending: { label: 'Chờ duyệt', tone: 'muted' },
  Approved: { label: 'Đã duyệt', tone: 'go' },
  Rejected: { label: 'Bị từ chối', tone: 'stop' },
  Withdrawn: { label: 'Đã rút', tone: 'muted' },
}

const SWAP: Record<SwapStatus, Status> = {
  AwaitingPeer: { label: 'Chờ đồng nghiệp', tone: 'muted' },
  AwaitingManager: { label: 'Chờ quản lý', tone: 'muted' },
  Approved: { label: 'Đã đổi', tone: 'go' },
  Declined: { label: 'Đồng nghiệp từ chối', tone: 'stop' },
  Rejected: { label: 'Quản lý từ chối', tone: 'stop' },
  Withdrawn: { label: 'Đã rút', tone: 'muted' },
}

export const requestStatus = (status: RequestStatus) => REQUEST[status]
export const swapStatus = (status: SwapStatus) => SWAP[status]
export const isSwapOpen = (status: SwapStatus) => status === 'AwaitingPeer' || status === 'AwaitingManager'

/** Leave is counted per shift in minutes; staff think in days of 8 hours: "3 ngày 4 giờ". */
export function leaveDuration(minutes: number): string {
  const days = Math.floor(minutes / 480)
  const hours = Math.round(((minutes % 480) / 60) * 10) / 10
  const parts = [days > 0 && `${days} ngày`, hours > 0 && `${String(hours).replace('.', ',')} giờ`].filter(Boolean)
  return parts.length > 0 ? parts.join(' ') : '0 giờ'
}

/** Days ahead staff can mark as free, and managers see. */
export const AVAILABILITY_DAYS = 14

export function availabilityText(a: Pick<Availability, 'fromTime' | 'toTime'> | undefined): string {
  if (!a) return 'Chưa báo'
  if (!a.fromTime || !a.toTime) return 'Rảnh cả ngày'
  return `Rảnh ${timeLabel(a.fromTime)}–${timeLabel(a.toTime)}`
}

/** "Sáng · T4 02/12" — a shift on a day, as requests mention it. */
export const shiftWhen = (date: string, shiftName: string) => `${shiftName} · ${dayLabel(date).weekday} ${dayLabel(date).date}`
