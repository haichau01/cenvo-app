import { Link } from 'react-router'
import { Wordmark } from '@/components/cenvo/Wordmark'
import { Button } from '@/components/ui/Button'
import { useLogout } from '@/features/auth/api/auth'
import { canWorkAcrossBranches, currentBranchName } from '@/features/auth/lib/branches'
import { isManager } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { ScreenSection } from '../components/ScreenTiles'
import { TodayDashboard } from '../components/TodayDashboard'
import { homeSections } from '../lib/homeLinks'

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
        <nav aria-label="Màn làm việc" className="mt-8">
          {homeSections(user).map((section) => <ScreenSection key={section.id} section={section} />)}
        </nav>
      </main>
    </div>
  )
}
