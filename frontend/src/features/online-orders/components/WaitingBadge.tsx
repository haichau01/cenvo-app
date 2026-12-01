import { useOnlineInbox } from '../api'
import { sortInbox } from '../lib/inbox'

/** Count of online orders waiting for the cashier, on the café rail; nothing when there are none. */
export function WaitingBadge() {
  const inbox = useOnlineInbox()
  const waiting = sortInbox(inbox.data ?? []).toAct.length
  if (waiting === 0) return null
  return (
    <span aria-label={`${waiting} đơn chờ`}
      className="absolute -top-1 -right-1 flex h-5 min-w-5 items-center justify-center rounded-full bg-lane px-1 text-caption font-bold text-ink tabular-nums">
      {waiting}
    </span>
  )
}
