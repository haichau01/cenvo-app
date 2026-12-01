import type { ReactNode } from 'react'
import { Link } from 'react-router'

interface QueryStateProps {
  query: { isPending: boolean; error: Error | null }
  isEmpty: boolean
  emptyText: string
  children: ReactNode
}

/** Loading skeleton, error and empty states for a list, so every page handles them the same way. */
export function QueryState({ query, isEmpty, emptyText, children }: QueryStateProps) {
  if (query.error) return <p role="alert" className="rounded-[10px] bg-surface p-4 text-stop">{query.error.message}</p>
  if (query.isPending) {
    return (
      <div aria-busy className="flex flex-col gap-2">
        {[0, 1, 2].map((i) => <div key={i} className="h-24 animate-pulse rounded-[10px] bg-surface" />)}
      </div>
    )
  }
  if (isEmpty) {
    return (
      <div className="flex flex-col items-center gap-3 rounded-[10px] bg-surface px-6 py-10 text-center">
        <p className="text-ink-muted">{emptyText}</p>
        <Link to="/" className="inline-flex min-h-12 items-center font-medium text-(--module) underline underline-offset-2">Về trang chủ</Link>
      </div>
    )
  }
  return <>{children}</>
}
