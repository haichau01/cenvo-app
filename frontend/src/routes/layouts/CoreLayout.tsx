import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import {
  BarChart3, Car, ChevronDown, Coffee, Globe, House, Package, Settings, ShoppingBag, Users, Wrench, type LucideIcon,
} from 'lucide-react'
import type { UserIdentity } from '@/lib/api/types'
import { canCheckout, canManageStock, canWash, isManager, isOwner, worksCafe } from '@/lib/auth/roles'
import { Wordmark } from '@/components/cenvo/Wordmark'
import { currentBranchName } from '@/features/auth/lib/branches'
import { useSession } from '@/lib/auth/session'

interface NavItem {
  to: string
  label: string
  end?: boolean
  /** Hide items the user's role cannot open (UI only). */
  visible?: (user: UserIdentity) => boolean
}

interface NavGroup {
  title: string
  icon: LucideIcon
  /** Module stripe colour shown on the group icon; core groups use ink. */
  module?: 'cafe' | 'wash'
  items: NavItem[]
  /** Hide groups the user's role cannot open (UI only). */
  visible?: (user: UserIdentity) => boolean
}

interface NavTier {
  /** Small heading above the tier; the daily-work tier has none. */
  title?: string
  groups: NavGroup[]
}

/** Daily work first (what staff open every shift), management below, settings last. */
const TIERS: NavTier[] = [
  {
    groups: [
      { title: 'Cà phê', icon: Coffee, module: 'cafe', visible: worksCafe,
        items: [
          { to: '/pos', label: 'Bán hàng' },
          { to: '/pha-che', label: 'Pha chế' },
          { to: '/don-online', label: 'Đơn online', visible: canCheckout },
        ] },
      { title: 'Rửa xe', icon: Car, module: 'wash', visible: canWash,
        items: [
          { to: '/rua-xe', label: 'Hàng chờ', end: true },
          { to: '/rua-xe/khach-hang', label: 'Khách hàng' },
          { to: '/rua-xe/dich-vu', label: 'Dịch vụ & gói', visible: isManager },
          { to: '/rua-xe/hoa-hong', label: 'Hoa hồng', visible: isManager },
          { to: '/rua-xe/nhac-khach', label: 'Nhắc khách', visible: isManager },
        ] },
      { title: 'Gia dụng', icon: ShoppingBag, visible: canCheckout,
        items: [
          { to: '/gia-dung/ban', label: 'Bán hàng' },
          { to: '/gia-dung/hoa-don', label: 'Hóa đơn' },
          { to: '/gia-dung/khach-hang', label: 'Khách hàng' },
          { to: '/gia-dung/bao-hanh', label: 'Bảo hành' },
          { to: '/gia-dung/cong-no', label: 'Công nợ', visible: isManager },
          { to: '/gia-dung/so-quy', label: 'Sổ quỹ', visible: isManager },
          { to: '/gia-dung/bang-gia', label: 'Bảng giá nhóm', visible: isManager },
        ] },
      { title: 'Kho', icon: Package, visible: canManageStock,
        items: [{ to: '/kho/ton-kho', label: 'Tồn kho' }, { to: '/kho/phieu', label: 'Phiếu kho' }] },
    ],
  },
  {
    title: 'Quản lý',
    groups: [
      { title: 'Nhân sự', icon: Users, visible: isManager,
        items: [
          { to: '/nhan-su', label: 'Nhân viên', visible: isOwner },
          { to: '/lich-truc', label: 'Lịch trực', end: true },
          { to: '/lich-truc/yeu-cau', label: 'Yêu cầu ca' },
          { to: '/cham-cong/quan-ly', label: 'Chấm công' },
          { to: '/thuong-phat', label: 'Thưởng, phạt, tạm ứng' },
          { to: '/luong', label: 'Bảng lương', visible: isOwner },
        ] },
      { title: 'Thiết bị', icon: Wrench, visible: isManager,
        items: [{ to: '/thiet-bi', label: 'Danh sách thiết bị', end: true }, { to: '/thiet-bi/phieu', label: 'Sửa chữa, bảo trì' }] },
      { title: 'Bán online', icon: Globe, visible: isManager, items: [{ to: '/ban-online', label: 'Món & hàng online' }] },
      { title: 'Báo cáo', icon: BarChart3, visible: isManager, items: [{ to: '/bao-cao', label: 'Báo cáo' }] },
      { title: 'Thiết lập', icon: Settings, visible: isOwner, items: [{ to: '/thiet-lap', label: 'Thiết lập' }] },
    ],
  },
]

const MODULE_TEXT = { cafe: 'text-robusta', wash: 'text-foam' } as const
const COLLAPSED_KEY = 'cenvo.nav.collapsed'

/**
 * Back-office shell. Desktop (≥ 1024px): 240px sidebar with the module stripe, content aligned left.
 * Phone/tablet: a top bar whose ☰ button opens the same navigation as a drawer from the left.
 */
export function CoreLayout() {
  // The drawer is open only for the page it was opened on, so following one of its links closes it.
  const { pathname } = useLocation()
  const [drawerPath, setDrawerPath] = useState<string | null>(null)
  const drawerOpen = drawerPath === pathname
  const setDrawerOpen = (value: boolean) => setDrawerPath(value ? pathname : null)
  return (
    <div data-module="core" className="grid min-h-dvh bg-concrete max-lg:grid-rows-[auto_1fr] lg:grid-cols-[15rem_1fr]">
      <aside className="sticky top-0 hidden h-dvh flex-col gap-6 border-l-4 border-(--module) bg-surface px-4 py-5 lg:flex">
        <SideNav />
      </aside>
      <TopBar onMenu={() => setDrawerOpen(true)} />
      <NavDrawer open={drawerOpen} onClose={() => setDrawerOpen(false)} />
      <main className="min-w-0 px-4 py-4 sm:px-6 lg:px-8 lg:py-6">
        <Outlet />
      </main>
    </div>
  )
}

/** Wordmark, role-filtered groups and the signed-in user: shared by the sidebar and the drawer. */
function SideNav() {
  const user = useSession()!.user
  const { pathname } = useLocation()
  const [toggled, setToggled] = useState<Record<string, boolean>>(readToggled)

  const toggle = (title: string, open: boolean) => {
    const next = { ...toggled, [title]: !open }
    setToggled(next)
    localStorage.setItem(COLLAPSED_KEY, JSON.stringify(next))
  }

  const tiers = TIERS
    .map((tier) => ({
      ...tier,
      groups: tier.groups
        .filter((group) => group.visible?.(user) ?? true)
        .map((group) => ({ ...group, items: group.items.filter((item) => item.visible?.(user) ?? true) }))
        .filter((group) => group.items.length > 0),
    }))
    .filter((tier) => tier.groups.length > 0)

  return (
    <>
      <Link to="/" aria-label="Về trang chủ" className="self-start rounded-(--radius-control)"><Wordmark /></Link>
      <nav aria-label="Điều hướng" className="-mx-1 flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto overscroll-contain px-1">
        <SideLink item={{ to: '/', label: 'Trang chủ', end: true }} icon={House} />
        {tiers.map((tier) => (
          <div key={tier.title ?? 'work'} className="flex flex-col gap-0.5">
            {tier.title && <p className="mb-1 border-t border-line px-3 pt-4 text-caption text-ink-muted">{tier.title}</p>}
            {tier.groups.map((group) => {
              if (group.items.length === 1) return <SideLink key={group.title} item={group.items[0]} icon={group.icon} />
              const open = toggled[group.title] ?? group.items.some((item) => isWithin(pathname, item.to))
              return <SideGroup key={group.title} group={group} open={open} onToggle={() => toggle(group.title, open)} />
            })}
          </div>
        ))}
      </nav>
      <div className="flex items-center gap-3 border-t border-line pt-4 text-sm">
        <span aria-hidden className="flex size-9 shrink-0 items-center justify-center rounded-full bg-concrete font-semibold">
          {initials(user.fullName)}
        </span>
        <div className="min-w-0">
          <p className="truncate font-semibold">{user.fullName}</p>
          <p className="truncate text-ink-muted">{currentBranchName(user)}</p>
        </div>
      </div>
    </>
  )
}

function SideGroup({ group, open, onToggle }: { group: NavGroup; open: boolean; onToggle: () => void }) {
  const Icon = group.icon
  return (
    <div>
      <button type="button" onClick={onToggle} aria-expanded={open}
        className="flex h-11 w-full items-center gap-3 rounded-(--radius-control) px-3 font-medium text-ink hover:bg-concrete lg:h-10">
        <Icon aria-hidden className={`size-[18px] shrink-0 ${group.module ? MODULE_TEXT[group.module] : 'text-ink-muted'}`} />
        <span className="flex-1 text-left">{group.title}</span>
        <ChevronDown aria-hidden className={`size-4 text-ink-muted transition-transform motion-reduce:transition-none
          ${open ? '' : '-rotate-90'}`} />
      </button>
      {open && (
        <div className="my-0.5 ml-[1.3rem] flex flex-col gap-0.5 border-l border-line pl-2">
          {group.items.map((item) => <SideLink key={item.to} item={item} />)}
        </div>
      )}
    </div>
  )
}

/** True when `pathname` is `to` or one of its sub-pages. */
function isWithin(pathname: string, to: string) {
  return pathname === to || pathname.startsWith(`${to}/`)
}

function readToggled(): Record<string, boolean> {
  try {
    const saved: unknown = JSON.parse(localStorage.getItem(COLLAPSED_KEY) ?? '{}')
    return saved && typeof saved === 'object' ? saved as Record<string, boolean> : {}
  } catch {
    return {}
  }
}

function initials(fullName: string) {
  const words = fullName.trim().split(/\s+/)
  return ((words.at(-2)?.[0] ?? '') + (words.at(-1)?.[0] ?? '')).toUpperCase()
}

function TopBar({ onMenu }: { onMenu: () => void }) {
  const user = useSession()!.user
  return (
    <header className="sticky top-0 z-30 flex h-14 items-center gap-2 border-b border-l-4 border-b-line border-l-(--module)
      bg-surface pr-4 pl-[max(0.5rem,env(safe-area-inset-left))] lg:hidden">
      <button type="button" onClick={onMenu} aria-label="Mở menu"
        className="flex size-12 items-center justify-center rounded-(--radius-control) text-2xl hover:bg-ink/5">☰</button>
      <Link to="/" aria-label="Về trang chủ" className="rounded-(--radius-control)"><Wordmark /></Link>
      <span className="ml-auto truncate text-sm text-ink-muted">{currentBranchName(user)}</span>
    </header>
  )
}

/** Left drawer on the native <dialog> (focus trap, Esc, backdrop). */
function NavDrawer({ open, onClose }: { open: boolean; onClose: () => void }) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) dialog.showModal()
    if (!open && dialog.open) dialog.close()
  }, [open])

  // A tablet turned to landscape shows the sidebar; a hidden modal would still block the page, so close it.
  useEffect(() => {
    if (!open) return
    const desktop = window.matchMedia('(min-width: 64rem)')
    const closeOnDesktop = () => desktop.matches && ref.current?.close()
    desktop.addEventListener('change', closeOnDesktop)
    return () => desktop.removeEventListener('change', closeOnDesktop)
  }, [open])

  return (
    <dialog ref={ref} onClose={onClose} onClick={(event) => event.target === ref.current && onClose()}
      aria-label="Điều hướng"
      className="m-0 h-dvh max-h-none w-72 max-w-[85vw] bg-transparent p-0 backdrop:bg-ink/40 lg:hidden">
      {open && (
        <div className="flex h-full flex-col gap-6 border-l-4 border-(--module) bg-surface px-4 py-5 pb-safe shadow-overlay">
          <SideNav />
        </div>
      )}
    </dialog>
  )
}

/** A nav link; with `icon` it is a top-level row, without it a row inside an open group. */
function SideLink({ item, icon: Icon }: { item: NavItem; icon?: LucideIcon }) {
  return (
    <NavLink to={item.to} end={item.end}
      className={({ isActive }) => `flex items-center gap-3 rounded-(--radius-control) px-3
        ${Icon ? 'h-11 font-medium lg:h-10' : 'h-11 text-[0.9375rem] lg:h-9'}
        ${isActive ? 'bg-ink font-medium text-white' : 'text-ink hover:bg-concrete'}`}>
      {({ isActive }) => (
        <>
          {Icon && <Icon aria-hidden className={`size-[18px] shrink-0 ${isActive ? '' : 'text-ink-muted'}`} />}
          {item.label}
        </>
      )}
    </NavLink>
  )
}
