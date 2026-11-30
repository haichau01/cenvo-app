import type { AlertKind } from '@/lib/api/types'

export type Trend = 'up' | 'down' | 'same' | 'new'

export interface Change {
  trend: Trend
  /** Whole percent vs yesterday; null when yesterday had nothing (any amount today is "new"). */
  percent: number | null
}

/** Today vs yesterday, as words can say it: up / down x%, unchanged, or new (nothing yesterday). */
export function compareToYesterday(today: number, yesterday: number): Change {
  if (yesterday === 0) return { trend: today === 0 ? 'same' : 'new', percent: null }
  const percent = Math.round(((today - yesterday) / yesterday) * 100)
  if (percent === 0) return { trend: 'same', percent: 0 }
  return { trend: percent > 0 ? 'up' : 'down', percent: Math.abs(percent) }
}

export function changeText(change: Change): string {
  switch (change.trend) {
    case 'up': return `Tăng ${change.percent}% so với hôm qua`
    case 'down': return `Giảm ${change.percent}% so với hôm qua`
    case 'new': return 'Hôm qua chưa có doanh thu'
    default: return 'Bằng hôm qua'
  }
}

/** Where each alert is dealt with, and how its group is titled. */
export const ALERTS: Record<AlertKind, { title: string; to: string; action: string }> = {
  LowStock: { title: 'Tồn dưới mức tối thiểu', to: '/kho/ton-kho', action: 'Xem tồn kho' },
  MaintenanceDue: { title: 'Thiết bị đến hạn bảo trì', to: '/thiet-bi', action: 'Xem thiết bị' },
  MembershipExpiring: { title: 'Gói rửa xe sắp hết', to: '/rua-xe/nhac-khach', action: 'Nhắc khách' },
  OverdueDebt: { title: 'Khách nợ quá 30 ngày', to: '/gia-dung/cong-no', action: 'Xem công nợ' },
}
