import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { WarrantyLookup } from '@/lib/api/types'
import { formatDate } from '@/lib/format'
import { useReceiveClaim } from '../api/warranty'

/** Takes a sold unit in for warranty. Out-of-warranty units can still be taken in (as a paid repair). */
export function ClaimDialog({ sold, onClose }: { sold: WarrantyLookup; onClose: () => void }) {
  const receive = useReceiveClaim()
  const [serial, setSerial] = useState(sold.serials[0] ?? '')
  const [problem, setProblem] = useState('')
  return (
    <Dialog open onClose={onClose} title={`Nhận bảo hành · ${sold.productName}`}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={receive.isPending} disabled={!problem.trim()}
          onClick={() => receive.mutate({ invoiceLineId: sold.invoiceLineId, serialNo: serial || null, problem }, { onSuccess: onClose })}>
          Lập phiếu bảo hành
        </Button>
      </>}>
      <p className={`mb-4 font-medium ${sold.inWarranty ? 'text-go' : 'text-stop'}`}>
        {sold.inWarranty ? `Còn bảo hành đến ${formatDate(sold.warrantyUntil)}` : 'Đã hết bảo hành — nhận sửa có tính phí.'}
      </p>
      <div className="flex flex-col gap-4">
        {sold.serials.length > 0 && (
          <SelectField label="Serial máy" value={serial} onChange={setSerial} options={sold.serials.map((s) => ({ value: s, label: s }))} />
        )}
        <TextField label="Tình trạng hỏng" value={problem} autoFocus maxLength={2000} onChange={(e) => setProblem(e.target.value)} />
      </div>
      <FormError message={receive.error?.message} />
    </Dialog>
  )
}
