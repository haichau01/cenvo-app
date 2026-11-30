import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { BranchPicker } from '@/features/branches/BranchPicker'
import { sections } from './sections'

/** Phone-first shell: brand + branch on top, section tabs at the bottom; desktop is the same centred column. */
export function ShopLayout() {
  const { pathname } = useLocation()
  const module = sections.find((s) => pathname.startsWith(s.path))?.module ?? 'core'

  return (
    <div data-module={module} className="mx-auto flex min-h-dvh max-w-[1080px] flex-col">
      <header className="sticky top-0 z-10 flex items-center justify-between gap-4 bg-concrete/95 px-4 backdrop-blur">
        <Link to="/" className="flex min-h-12 items-center gap-2.5 font-display text-2xl leading-none font-bold">
          <span aria-hidden className="flex h-6 gap-1">
            <span className="w-1 rounded-full bg-robusta" />
            <span className="w-1 rounded-full bg-foam" />
          </span>
          Cenvo
        </Link>
        <BranchPicker />
      </header>
      <main className="flex-1 px-4 pt-2 pb-24">
        <Outlet />
      </main>
      <BottomTabs />
    </div>
  )
}

function BottomTabs() {
  return (
    <nav aria-label="Điều hướng chính" className="fixed inset-x-0 bottom-0 z-10 border-t border-line bg-surface pb-safe">
      <ul className="mx-auto grid max-w-[1080px] grid-cols-4">
        {sections.map(({ path, label, module, icon: Icon }) => (
          <li key={path} data-module={module}>
            <NavLink
              to={path}
              className={({ isActive }) =>
                `flex min-h-14 flex-col items-center justify-center gap-0.5 text-caption font-medium ${isActive ? 'text-(--module)' : 'text-ink-muted'}`}
            >
              <Icon aria-hidden className="size-5" />
              {label}
            </NavLink>
          </li>
        ))}
      </ul>
    </nav>
  )
}
