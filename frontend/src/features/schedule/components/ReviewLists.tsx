import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import { useDecideRequest, type RequestKind } from '../api/requests'

export interface ReviewRow {
  kind: RequestKind
  id: string
  who: string
  what: string
  detail?: string
}

/** One block of requests waiting for the manager: approve at once, reject with a reason. */
export function ReviewList({ title, rows, empty }: { title: string; rows: ReviewRow[]; empty: string }) {
  const decide = useDecideRequest()
  const [rejecting, setRejecting] = useState<ReviewRow | null>(null)

  function handleApprove(row: ReviewRow) {
    decide.mutate({ kind: row.kind, id: row.id, approve: true }, { onSuccess: () => toast.success(`Đã duyệt: ${row.who}`) })
  }

  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-display text-block font-semibold">{title} {rows.length > 0 && <span className="tabular-nums">({rows.length})</span>}</h2>
      <FormError message={decide.error?.message} />
      {rows.length === 0 && <p className="rounded-(--radius-panel) bg-surface px-4 py-3 text-ink-muted">{empty}</p>}
      {rows.length > 0 && (
        <ul className="divide-y divide-line rounded-(--radius-panel) bg-surface">
          {rows.map((row) => (
            <li key={row.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-2">
              <div>
                <p><span className="font-semibold">{row.who}</span> · {row.what}</p>
                {row.detail && <p className="text-caption text-ink-muted">{row.detail}</p>}
              </div>
              <div className="flex gap-2">
                <Button variant="secondary" onClick={() => setRejecting(row)}>Từ chối</Button>
                <Button busy={decide.isPending} onClick={() => handleApprove(row)}>Duyệt</Button>
              </div>
            </li>
          ))}
        </ul>
      )}
      {rejecting && <RejectDialog row={rejecting} onClose={() => setRejecting(null)} />}
    </section>
  )
}

function RejectDialog({ row, onClose }: { row: ReviewRow; onClose: () => void }) {
  const decide = useDecideRequest()
  const [reason, setReason] = useState('')

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    decide.mutate({ kind: row.kind, id: row.id, approve: false, reason }, { onSuccess: () => { toast.success('Đã từ chối'); onClose() } })
  }

  return (
    <Dialog open onClose={onClose} title={`Từ chối: ${row.who}`}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <p>{row.what}</p>
        <TextField label="Lý do (nhân viên sẽ thấy)" required maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />
        <FormError message={decide.error?.message} />
        <div className="flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" variant="danger" busy={decide.isPending} disabled={!reason.trim()}>Từ chối</Button>
        </div>
      </form>
    </Dialog>
  )
}
