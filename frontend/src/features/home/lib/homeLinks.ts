import {
  BarChart3, CalendarClock, CalendarDays, Car, ClipboardList, Coffee, CupSoda, Fingerprint, Inbox, Package,
  Plus, ScanLine, Scale, Settings, ShoppingBag, Users, Wallet, WalletCards, Wrench, Cog,
  type LucideIcon,
} from 'lucide-react'
import type { UserIdentity } from '@/lib/api/types'
import { canCheckout, canManageStock, canWash, isManager, isOwner, worksCafe } from '@/lib/auth/roles'

export type HomeModule = 'cafe' | 'wash' | 'core'

export interface HomeLink {
  to: string
  label: string
  icon: LucideIcon
  module: HomeModule
  /** Hidden when the user lacks the role. Omitted = everyone. */
  allow?: (user: UserIdentity) => boolean
}

export type HomeSectionId = 'work' | 'mine' | 'manage'

export interface HomeSection {
  id: HomeSectionId
  title: string
  links: HomeLink[]
}

const work: HomeLink[] = [
  { to: '/pos', label: 'Bán hàng', icon: Coffee, module: 'cafe', allow: worksCafe },
  { to: '/pha-che', label: 'Pha chế', icon: CupSoda, module: 'cafe', allow: worksCafe },
  { to: '/rua-xe', label: 'Hàng chờ rửa xe', icon: Car, module: 'wash', allow: canWash },
  { to: '/rua-xe/tiep-nhan', label: 'Tiếp nhận xe', icon: Plus, module: 'wash', allow: canWash },
  { to: '/gia-dung/ban', label: 'Bán gia dụng', icon: ShoppingBag, module: 'core', allow: canCheckout },
]

const mine: HomeLink[] = [
  { to: '/lich-cua-toi', label: 'Lịch làm', icon: CalendarDays, module: 'core' },
  { to: '/cham-cong', label: 'Chấm công', icon: Fingerprint, module: 'core' },
  { to: '/luong-cua-toi', label: 'Lương', icon: Wallet, module: 'core' },
  { to: '/bao-hong', label: 'Báo hỏng', icon: Wrench, module: 'core' },
]

const manage: HomeLink[] = [
  { to: '/kho/ton-kho', label: 'Kho', icon: Package, module: 'core', allow: canManageStock },
  { to: '/bao-cao', label: 'Báo cáo', icon: BarChart3, module: 'core', allow: isManager },
  { to: '/nhan-su', label: 'Nhân viên', icon: Users, module: 'core', allow: isOwner },
  { to: '/lich-truc', label: 'Lịch trực', icon: CalendarClock, module: 'core', allow: isManager },
  { to: '/lich-truc/yeu-cau', label: 'Yêu cầu ca', icon: Inbox, module: 'core', allow: isManager },
  { to: '/cham-cong/quan-ly', label: 'Chấm công', icon: ClipboardList, module: 'core', allow: isManager },
  { to: '/thuong-phat', label: 'Thưởng, phạt, tạm ứng', icon: Scale, module: 'core', allow: isManager },
  { to: '/luong', label: 'Bảng lương', icon: WalletCards, module: 'core', allow: isOwner },
  { to: '/thiet-bi', label: 'Thiết bị', icon: Cog, module: 'core', allow: isManager },
  { to: '/may-cham-cong', label: 'Máy chấm công', icon: ScanLine, module: 'core', allow: canCheckout },
  { to: '/thiet-lap', label: 'Thiết lập', icon: Settings, module: 'core', allow: isOwner },
]

/**
 * Home screen sections the user may open, empty ones dropped.
 * Managers come to run the branch, so "Quản lý" goes before their personal links.
 */
export function homeSections(user: UserIdentity): HomeSection[] {
  const visible = (links: HomeLink[]) => links.filter((link) => !link.allow || link.allow(user))
  const sections: HomeSection[] = [
    { id: 'work', title: 'Làm việc', links: visible(work) },
    { id: 'mine', title: 'Của tôi', links: visible(mine) },
    { id: 'manage', title: 'Quản lý', links: visible(manage) },
  ]
  const order: HomeSectionId[] = isManager(user) ? ['work', 'manage', 'mine'] : ['work', 'mine', 'manage']
  return order
    .map((id) => sections.find((section) => section.id === id)!)
    .filter((section) => section.links.length > 0)
}
