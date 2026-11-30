import { Link } from 'react-router'
import { useBranches, useCurrentBranch } from '@/features/branches/api'
import { sections } from '@/routes/sections'

/** Entry page: where the customer is ordering from, and the three ways in. */
export function HomePage() {
  const tiles = sections.filter((s) => s.pitch)

  return (
    <div className="flex flex-col gap-6 pt-4">
      <section>
        <h1 className="font-display text-screen font-semibold">Hôm nay bạn cần gì?</h1>
        <BranchLine />
      </section>
      <ul className="grid gap-3 sm:grid-cols-3">
        {tiles.map(({ path, label, module, icon: Icon, pitch }) => (
          <li key={path} data-module={module}>
            <Link
              to={path}
              className="flex h-full gap-3 rounded-[10px] border-l-4 border-(--module) bg-surface p-4 active:bg-concrete"
            >
              <Icon aria-hidden className="mt-0.5 size-6 shrink-0 text-(--module)" />
              <span>
                <span className="block font-display text-block font-semibold">{label}</span>
                <span className="mt-1 block text-ink-muted">{pitch}</span>
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </div>
  )
}

/** Fixed-height line under the title, so the tiles don't jump when branches load. */
function BranchLine() {
  const { error, isPending } = useBranches()
  const branch = useCurrentBranch()
  const text = error
    ? error.message
    : branch && [branch.name, branch.address].filter(Boolean).join(' · ')
  if (!text && !isPending) return <p className="mt-1 min-h-6 text-ink-muted">Hiện chưa có chi nhánh nào nhận khách.</p>
  return <p className={`mt-1 min-h-6 ${error ? 'text-stop' : 'text-ink-muted'}`}>{text}</p>
}
