import { Link } from 'react-router'
import { Wordmark } from '@/components/cenvo/Wordmark'
import { Button } from '@/components/ui/Button'
import { useLogout } from '@/features/auth/api/auth'
import { canWorkAcrossBranches, currentBranchName } from '@/features/auth/lib/branches'
import { canCheckout, canManageStock, canWash, isManager, isOwner } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { TodayDashboard } from '../components/TodayDashboard'

/** Temporary home page after login — entry to POS, kitchen, car wash and inventory. */
export function HomePage() {
  const user = useSession()!.user
  const logout = useLogout()
  const canSwitch = user.branches.length > 1 || (canWorkAcrossBranches(user) && user.branches.length > 0)

  return (
    <div className="min-h-dvh bg-concrete">
      <header className="flex h-16 items-center gap-4 border-b border-line bg-surface px-6 max-sm:gap-2 max-sm:px-4">
        <Wordmark />
        {/* Phones: branch and name are already in the greeting below. */}
        <span className="ml-2 rounded-full bg-concrete px-3 py-1 text-sm font-medium text-ink max-sm:hidden">{currentBranchName(user)}</span>
        <span className="ml-auto text-sm text-ink-muted max-sm:hidden">{user.fullName}</span>
        <span aria-hidden className="flex-1 sm:hidden" />
        {canSwitch && (
          <Link to="/chon-chi-nhanh" state={{ from: '/' }} className="rounded-(--radius-control) px-3 py-2 text-sm font-medium text-ink hover:bg-ink/5 max-sm:px-2">
            Đổi chi nhánh
          </Link>
        )}
        <Button variant="secondary" onClick={() => logout.mutate()} busy={logout.isPending}>
          Đăng xuất
        </Button>
      </header>
      <main className="mx-auto max-w-6xl px-6 py-10 max-sm:px-4 max-sm:py-6">
        <h1 className="font-display text-screen font-semibold text-ink">Chào {user.fullName}</h1>
        <p className="mt-2 text-ink-muted">
          Bạn đã đăng nhập vào {currentBranchName(user)}.
        </p>
        {isManager(user) && <div className="mt-8"><TodayDashboard /></div>}
        <nav aria-label="Màn làm việc" className="mt-8 flex flex-wrap gap-3">
          <ScreenLink to="/lich-cua-toi" module="core">Lịch của tôi</ScreenLink>
          <ScreenLink to="/cham-cong" module="core">Chấm công của tôi</ScreenLink>
          <ScreenLink to="/luong-cua-toi" module="core">Lương của tôi</ScreenLink>
          <ScreenLink to="/bao-hong" module="core">Báo hỏng thiết bị</ScreenLink>
          {canCheckout(user) && <ScreenLink to="/may-cham-cong" module="core">Máy chấm công</ScreenLink>}
          <ScreenLink to="/pos" module="cafe">Mở màn bán hàng</ScreenLink>
          <ScreenLink to="/pha-che" module="cafe">Màn pha chế</ScreenLink>
          {canWash(user) && <ScreenLink to="/rua-xe" module="wash">Hàng chờ rửa xe</ScreenLink>}
          {canWash(user) && <ScreenLink to="/rua-xe/tiep-nhan" module="wash">Tiếp nhận xe</ScreenLink>}
          {canManageStock(user) && <ScreenLink to="/kho/ton-kho" module="core">Kho</ScreenLink>}
          {isManager(user) && <ScreenLink to="/bao-cao" module="core">Báo cáo</ScreenLink>}
          {isOwner(user) && <ScreenLink to="/nhan-su" module="core">Nhân viên</ScreenLink>}
          {isManager(user) && <ScreenLink to="/lich-truc" module="core">Lịch trực</ScreenLink>}
          {isManager(user) && <ScreenLink to="/lich-truc/yeu-cau" module="core">Yêu cầu ca</ScreenLink>}
          {isManager(user) && <ScreenLink to="/cham-cong/quan-ly" module="core">Chấm công</ScreenLink>}
          {isManager(user) && <ScreenLink to="/thuong-phat" module="core">Thưởng, phạt, tạm ứng</ScreenLink>}
          {isOwner(user) && <ScreenLink to="/luong" module="core">Bảng lương</ScreenLink>}
          {isManager(user) && <ScreenLink to="/thiet-bi" module="core">Thiết bị</ScreenLink>}
          {isOwner(user) && <ScreenLink to="/thiet-lap" module="core">Thiết lập</ScreenLink>}
        </nav>
      </main>
    </div>
  )
}

function ScreenLink({ to, module, children }: { to: string; module: 'cafe' | 'wash' | 'core'; children: string }) {
  return (
    <Link to={to} data-module={module}
      className="inline-flex h-14 items-center rounded-(--radius-control) bg-(--module) px-6 text-lg font-semibold text-white">
      {children}
    </Link>
  )
}
