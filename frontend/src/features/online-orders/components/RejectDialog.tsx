import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { OnlineOrder } from '@/lib/api/types'
import { useRejectOnlineOrder } from '../api'

const QUICK_REASONS = ['Hết món', 'Quán sắp đóng cửa', 'Quán đang quá đông', 'Không nhận được chuyển khoản']

/** Turns an order down with a reason the customer will read; for a transfer, says whether the money arrived. */
export function RejectDialog({ order, onClose }: { order: OnlineOrder | null; onClose: () => void }) {
  return (
    <Dialog open={order !== null} onClose={onClose} title={`Từ chối ${order?.code ?? ''}`}>
      {order && <RejectForm key={order.id} order={order} onDone={onClose} />}
    </Dialog>
  )
}

function RejectForm({ order, onDone }: { order: OnlineOrder; onDone: () => void }) {
  const [reason, setReason] = useState('')
  const [moneyReceived, setMoneyReceived] = useState(false)
  const reject = useRejectOnlineOrder()
  const isTransfer = order.payment === 'Transfer'

  const handleReject = () => reject.mutate({ id: order.id, input: { reason, moneyReceived: isTransfer && moneyReceived } }, {
    onSuccess: () => {
      toast.success(`Đã từ chối ${order.code}`)
      onDone()
    },
  })

  return (
    <div className="flex flex-col gap-4 p-6">
      <div className="flex flex-wrap gap-2">
        {QUICK_REASONS.filter((r) => isTransfer || !r.includes('chuyển khoản')).map((r) => (
          <button key={r} type="button" aria-pressed={reason === r} onClick={() => setReason(r)}
            className="h-10 rounded-full border border-line px-4 aria-pressed:border-ink aria-pressed:bg-ink aria-pressed:text-white">
            {r}
          </button>
        ))}
      </div>
      <TextField label="Lý do (khách sẽ đọc)" value={reason} maxLength={200} onChange={(e) => setReason(e.target.value)} />
      {isTransfer && (
        <label className="flex min-h-12 items-center gap-3">
          <input type="checkbox" checked={moneyReceived} onChange={(e) => setMoneyReceived(e.target.checked)} className="size-5 accent-ink" />
          <span>Khách đã chuyển tiền (sẽ ghi là cần hoàn tiền)</span>
        </label>
      )}
      <FormError message={reject.error?.message} />
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onDone}>Thôi</Button>
        <Button variant="danger" busy={reject.isPending} disabled={!reason.trim()} onClick={handleReject}>Từ chối đơn</Button>
      </div>
    </div>
  )
}
