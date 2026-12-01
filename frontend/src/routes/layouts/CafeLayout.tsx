import { Outlet } from 'react-router'
import { WaitingBadge } from '@/features/online-orders/components/WaitingBadge'
import { canCheckout } from '@/lib/auth/roles'
import { OfflineBanner, TouchRail, type RailItem } from './TouchRail'

const NAV: RailItem[] = [
  { to: '/pos', label: 'Bán hàng', glyph: '☕' },
  { to: '/pha-che', label: 'Pha chế', glyph: '⏲' },
  { to: '/don-online', label: 'Đơn online', glyph: '🛍', visible: canCheckout, badge: WaitingBadge },
  { to: '/', label: 'Trang chủ', glyph: '⌂' },
]

/** Cafe module shell: robusta stripe + narrow touch rail on the left (tablet), bottom tab bar on phones. */
export function CafeLayout() {
  return (
    <div data-module="cafe" className="grid h-dvh grid-cols-[5rem_1fr] overflow-hidden bg-concrete max-sm:grid-cols-1 max-sm:grid-rows-[1fr_auto]">
      <TouchRail label="Phân hệ Cà phê" items={NAV} activeClass="bg-robusta-bright/30" />
      <div className="flex min-h-0 min-w-0 flex-col">
        <OfflineBanner />
        <Outlet />
      </div>
    </div>
  )
}
