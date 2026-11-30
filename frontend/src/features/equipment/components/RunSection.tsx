import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { AssetDetail } from '@/lib/api/types'
import { formatShortDateTime } from '@/lib/format'
import { useRunReading } from '../api/assets'
import { RUN_SOURCE, formatHours } from '../lib/labels'

/** Run-time ledger: washes add the services' minutes, a manager can set the total from the machine's hour meter. */
export function RunSection({ asset }: { asset: AssetDetail }) {
  const [reading, setReading] = useState(false)
  const canEdit = asset.status !== 'Retired'
  return (
    <section className="flex flex-col gap-3 rounded-(--radius-panel) bg-surface p-4">
      <div className="flex items-center justify-between">
        <h2 className="font-display text-block font-semibold">Giờ chạy · <span className="tabular-nums">{formatHours(asset.runHours)}</span></h2>
        {canEdit && <Button variant="secondary" onClick={() => setReading(true)}>Đọc đồng hồ</Button>}
      </div>
      {asset.recentRuns.length === 0 && <p className="text-ink-muted">Chưa có giờ chạy. Gắn dịch vụ rửa xe bên dưới để máy tự cộng giờ.</p>}
      {asset.recentRuns.length > 0 && (
        <div className="overflow-x-auto"><table className="w-full text-table">
          <tbody className="divide-y divide-line">
            {asset.recentRuns.map((r) => (
              <tr key={r.id} className="h-10">
                <td className="tabular-nums text-ink-muted">{formatShortDateTime(r.at)}</td>
                <td>{RUN_SOURCE[r.source]} {r.refCode && <span className="text-ink-muted">{r.refCode}</span>}</td>
                <td className="text-ink-muted">{r.note}</td>
                <td className={`text-right tabular-nums ${r.minutes < 0 ? 'text-stop' : ''}`}>
                  {r.minutes < 0 ? '−' : '+'}{Math.abs(r.minutes)} phút
                </td>
              </tr>
            ))}
          </tbody>
        </table></div>
      )}
      {reading && <RunReadingDialog asset={asset} onClose={() => setReading(false)} />}
    </section>
  )
}

function RunReadingDialog({ asset, onClose }: { asset: AssetDetail; onClose: () => void }) {
  const save = useRunReading()
  const [hours, setHours] = useState(String(asset.runHours))
  const [note, setNote] = useState('Đọc đồng hồ máy')
  return (
    <Dialog open onClose={onClose} title={`Số giờ trên đồng hồ ${asset.name}`}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Để sau</Button>
        <Button busy={save.isPending} disabled={hours === '' || !note.trim()}
          onClick={() => save.mutate({ id: asset.id, runHours: Number(hours), note }, {
            onSuccess: () => { toast.success('Đã cập nhật giờ chạy'); onClose() },
          })}>Lưu giờ chạy</Button>
      </>}>
      <div className="flex flex-col gap-4">
        <p className="text-ink-muted">Hệ thống ghi phần chênh lệch so với {formatHours(asset.runHours)} hiện tại.</p>
        <TextField label="Tổng giờ chạy" type="number" min={0} step="0.1" value={hours} onChange={(e) => setHours(e.target.value)} />
        <TextField label="Ghi chú" required maxLength={500} value={note} onChange={(e) => setNote(e.target.value)} />
        <FormError message={save.error?.message} />
      </div>
    </Dialog>
  )
}
