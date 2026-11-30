import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router'
import type { HomeLink, HomeSection } from '../lib/homeLinks'

/** One home section: big module-coloured tiles for daily work, quiet tiles or a list for the rest. */
export function ScreenSection({ section }: { section: HomeSection }) {
  return (
    <section aria-labelledby={`home-${section.id}`} className="mt-8 first:mt-0">
      <h2 id={`home-${section.id}`} className="font-display text-block font-semibold text-ink">{section.title}</h2>
      {section.id === 'work' ? <WorkGrid links={section.links} /> : <QuietGrid links={section.links} asList={section.id === 'manage'} />}
    </section>
  )
}

function WorkGrid({ links }: { links: HomeLink[] }) {
  return (
    <ul className="mt-3 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
      {links.map(({ to, label, icon: Icon, module }) => (
        <li key={to}>
          <Link to={to} data-module={module}
            className={`flex h-28 flex-col justify-between rounded-(--radius-panel) bg-(--module) p-4 text-white
              hover:brightness-110 active:brightness-95 sm:h-32`}>
            <Icon aria-hidden className="size-7" strokeWidth={2} />
            <span className="text-lg leading-tight font-semibold">{label}</span>
          </Link>
        </li>
      ))}
    </ul>
  )
}

/**
 * White tiles with a tinted icon. With `asList`, phones get a single-column list (long admin menus
 * scan better as rows); from `sm` up it is the same tile grid.
 */
function QuietGrid({ links, asList }: { links: HomeLink[]; asList: boolean }) {
  const grid = asList
    ? 'divide-y divide-line overflow-hidden rounded-(--radius-panel) border border-line bg-surface sm:grid sm:grid-cols-3 sm:gap-3 sm:divide-y-0 sm:overflow-visible sm:rounded-none sm:border-0 sm:bg-transparent lg:grid-cols-5'
    : 'grid grid-cols-2 gap-3 sm:grid-cols-4 lg:grid-cols-5'
  const tile = asList
    ? 'flex min-h-14 items-center gap-3 px-4 py-3 sm:rounded-(--radius-panel) sm:border sm:border-line sm:bg-surface'
    : 'flex min-h-14 items-center gap-3 rounded-(--radius-panel) border border-line bg-surface px-4 py-3'
  return (
    <ul className={`mt-3 ${grid}`}>
      {links.map(({ to, label, icon: Icon, module }) => (
        <li key={to}>
          <Link to={to} data-module={module} className={`${tile} h-full text-ink hover:bg-concrete active:bg-line/60`}>
            <Icon aria-hidden className="size-5 shrink-0 text-(--module)" strokeWidth={2} />
            <span className="flex-1 leading-tight font-medium">{label}</span>
            {asList && <ChevronRight aria-hidden className="size-4 shrink-0 text-ink-muted sm:hidden" />}
          </Link>
        </li>
      ))}
    </ul>
  )
}
