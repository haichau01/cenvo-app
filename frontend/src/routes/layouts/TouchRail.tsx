import type { ComponentType } from 'react'
import { NavLink } from 'react-router'
import type { UserIdentity } from '@/lib/api/types'
import { useSession } from '@/lib/auth/session'
import { useRealtimeConnected } from '@/lib/realtime'

export interface RailItem {
  to: string
  label: string
  glyph: string
  /** Hide items the user's role cannot open (UI only). */
  visible?: (user: UserIdentity) => boolean
  /** Small count shown on the item (e.g. orders waiting). */
  badge?: ComponentType
}

/**
 * Narrow touch rail on the left of tablet screens, with the module stripe (colour comes from data-module).
 * On phones it becomes a bottom tab bar (stripe on top), within thumb reach.
 * `activeClass`: background of the current screen, in the module's bright colour.
 */
export function TouchRail({ label, items, activeClass }: { label: string; items: RailItem[]; activeClass: string }) {
  const user = useSession()?.user
  return (
    <nav aria-label={label} className="flex flex-col items-center gap-2 border-l-4 border-(--module) bg-ink py-4 text-white
      max-sm:order-last max-sm:flex-row max-sm:gap-1 max-sm:border-t-4 max-sm:border-l-0 max-sm:px-2 max-sm:pt-1
      max-sm:pb-[max(0.25rem,env(safe-area-inset-bottom))]">
      {items.filter((item) => !item.visible || (user && item.visible(user))).map((item) => (
        <NavLink key={item.to} to={item.to} end
          className={({ isActive }) => `flex h-16 w-16 flex-col items-center justify-center gap-0.5 rounded-(--radius-panel)
            text-center text-caption max-sm:h-14 max-sm:w-auto max-sm:flex-1
            ${isActive ? `${activeClass} text-white` : 'text-white/70 active:bg-white/10'}`}>
          <span className="relative text-xl leading-none">
            <span aria-hidden>{item.glyph}</span>
            {item.badge && <item.badge />}
          </span>
          {item.label}
        </NavLink>
      ))}
      <span title={user?.fullName} className="mt-auto flex size-10 items-center justify-center rounded-full bg-white/15 font-semibold max-sm:hidden">
        {user?.fullName.trim().split(/\s+/).at(-1)?.[0] ?? '?'}
      </span>
    </nav>
  )
}

export function OfflineBanner() {
  const connected = useRealtimeConnected()
  if (connected) return null
  return (
    <div role="status" className="bg-lane px-4 py-2 text-center text-sm font-medium text-ink">
      Mất kết nối — dữ liệu có thể chưa mới. Đang thử kết nối lại…
    </div>
  )
}
