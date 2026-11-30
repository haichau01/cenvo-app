import { useEffect, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router'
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

interface NavSection {
  title: string
  items: NavItem[]
  /** Hide sections the user's role cannot open (UI only). */
  visible?: (user: UserIdentity) => boolean
}

const SECTIONS: NavSection[] = [
  { title: 'Báo cáo', items: [{ to: '/bao-cao', label: 'Doanh thu' }], visible: isManager },
  {
    title: 'Thiết bị',
    items: [{ to: '/thiet-bi', label: 'Thiết bị', end: true }, { to: '/thiet-bi/phieu', label: 'Sửa chữa, bảo trì' }],
    visible: isManager,
  },
  {
    title: 'Gia dụng',
    items: [
      { to: '/gia-dung/ban', label: 'Bán hàng' },
      { to: '/gia-dung/hoa-don', label: 'Hóa đơn' },
      { to: '/gia-dung/khach-hang', label: 'Khách hàng' },
      { to: '/gia-dung/bao-hanh', label: 'Bảo hành' },
      { to: '/gia-dung/cong-no', label: 'Công nợ', visible: isManager },
      { to: '/gia-dung/so-quy', label: 'Sổ quỹ', visible: isManager },
      { to: '/gia-dung/bang-gia', label: 'Bảng giá nhóm', visible: isManager },
    ],
    visible: canCheckout,
  },
  { title: 'Kho', items: [{ to: '/kho/ton-kho', label: 'Tồn kho' }, { to: '/kho/phieu', label: 'Phiếu kho' }], visible: canManageStock },
  { title: 'Cà phê', items: [{ to: '/pos', label: 'Bán hàng' }, { to: '/pha-che', label: 'Pha chế' }], visible: worksCafe },
  { title: 'Rửa xe', items: [{ to: '/rua-xe', label: 'Hàng chờ', end: true }, { to: '/rua-xe/khach-hang', label: 'Khách hàng' }], visible: canWash },
  {
    title: 'Quản lý rửa xe',
    items: [
      { to: '/rua-xe/dich-vu', label: 'Dịch vụ & gói' },
      { to: '/rua-xe/hoa-hong', label: 'Hoa hồng' },
      { to: '/rua-xe/nhac-khach', label: 'Nhắc khách' },
    ],
    visible: isManager,
  },
  {
    title: 'Nhân sự',
    items: [
      { to: '/nhan-su', label: 'Nhân viên', visible: isOwner },
      { to: '/lich-truc', label: 'Lịch trực', end: true },
      { to: '/lich-truc/yeu-cau', label: 'Yêu cầu ca' },
      { to: '/cham-cong/quan-ly', label: 'Chấm công' },
      { to: '/thuong-phat', label: 'Thưởng, phạt, tạm ứng' },
      { to: '/luong', label: 'Bảng lương', visible: isOwner },
    ],
    visible: isManager,
  },
  { title: 'Hệ thống', items: [{ to: '/thiet-lap', label: 'Thiết lập' }], visible: isOwner },
  { title: '', items: [{ to: '/', label: 'Trang chủ', end: true }] },
]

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
    <div data-module="core" className="grid min-h-dvh bg-concrete lg:grid-cols-[15rem_1fr]">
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

/** Wordmark, role-filtered sections and the signed-in user: shared by the sidebar and the drawer. */
function SideNav() {
  const user = useSession()!.user
  return (
    <>
      <Link to="/" aria-label="Về trang chủ" className="self-start rounded-(--radius-control)"><Wordmark /></Link>
      <nav aria-label="Điều hướng" className="-mx-1 flex min-h-0 flex-1 flex-col gap-5 overflow-y-auto overscroll-contain px-1">
        {SECTIONS.filter((section) => section.visible?.(user) ?? true).map((section) => (
          <div key={section.title || 'other'} className="flex flex-col gap-1">
            {section.title && <p className="px-3 text-caption text-ink-muted">{section.title}</p>}
            {section.items.filter((item) => item.visible?.(user) ?? true).map((item) => <SideLink key={item.to} item={item} />)}
          </div>
        ))}
      </nav>
      <div className="border-t border-line pt-4 text-sm">
        <p className="font-semibold">{user.fullName}</p>
        <p className="text-ink-muted">{currentBranchName(user)}</p>
      </div>
    </>
  )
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

function SideLink({ item }: { item: NavItem }) {
  return (
    <NavLink to={item.to} end={item.end}
      className={({ isActive }) => `flex h-11 items-center rounded-(--radius-control) px-3 font-medium
        ${isActive ? 'bg-ink text-white' : 'text-ink hover:bg-concrete'}`}>
      {item.label}
    </NavLink>
  )
}
