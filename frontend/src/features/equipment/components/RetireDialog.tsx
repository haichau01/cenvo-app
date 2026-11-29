import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { AssetDetail } from '@/lib/api/types'
import { vnDate } from '@/lib/format'
import { useRetireAsset } from '../api/assets'

/** Dispose of a machine: it stops depreciating and no longer counts run time. Kept for history. */
export function RetireDialog({ asset, onClose }: { asset: AssetDetail; onClose: () => void }) {
  const retire = useRetireAsset()
  const [today] = useState(() => vnDate(Date.now()))
  const [retiredOn, setRetiredOn] = useState(today)
  const [reason, setReason] = useState('')
  return (
    <Dialog open onClose={onClose} title={`Thanh lý ${asset.name}`}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Để sau</Button>
        <Button variant="danger" busy={retire.isPending} disabled={!reason.trim()}
          onClick={() => retire.mutate({ id: asset.id, retiredOn, reason }, {
            onSuccess: () => { toast.success(`Đã thanh lý ${asset.name}`); onClose() },
          })}>Thanh lý</Button>
      </>}>
      <div className="flex flex-col gap-4">
        <p className="text-ink-muted">Máy ngừng khấu hao sau tháng thanh lý và không cộng giờ chạy nữa. Lịch sử vẫn được giữ.</p>
        <TextField label="Ngày thanh lý" type="date" required min={asset.purchasedOn} max={today} value={retiredOn}
          onChange={(e) => setRetiredOn(e.target.value)} />
        <TextField label="Lý do" required maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)}
          placeholder="Ví dụ: hỏng nặng, bán lại" />
        <FormError message={retire.error?.message} />
      </div>
    </Dialog>
  )
}
