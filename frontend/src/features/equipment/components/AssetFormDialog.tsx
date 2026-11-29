import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { MoneyField } from '@/components/ui/MoneyField'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { AssetDetail } from '@/lib/api/types'
import { vnDate } from '@/lib/format'
import { useSaveAsset } from '../api/assets'
import { assetFormFrom, emptyAssetForm, toAssetInput, type AssetForm } from '../lib/assetForm'

/** Create or edit a machine record. Depreciation inputs (price, salvage, months) drive the book value. */
export function AssetFormDialog({ asset, onClose, onSaved }: { asset?: AssetDetail; onClose: () => void; onSaved?: (id: string) => void }) {
  const save = useSaveAsset()
  const [today] = useState(() => vnDate(Date.now()))
  const [form, setForm] = useState<AssetForm>(() => (asset ? assetFormFrom(asset) : emptyAssetForm(today)))
  const set = (changes: Partial<AssetForm>) => setForm((current) => ({ ...current, ...changes }))

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate({ id: asset?.id, input: toAssetInput(form) }, {
      onSuccess: (id) => { toast.success(asset ? 'Đã lưu thiết bị' : `Đã thêm ${form.name}`); onSaved?.(id); onClose() },
    })
  }

  return (
    <Dialog open onClose={onClose} title={asset ? `Sửa ${asset.name}` : 'Thêm thiết bị'} className="max-w-2xl">
      <form onSubmit={handleSubmit} className="grid grid-cols-2 gap-4">
        <TextField label="Mã tài sản" required maxLength={30} value={form.code} onChange={(e) => set({ code: e.target.value })}
          placeholder="Ví dụ: MRA-01" />
        <TextField label="Tên thiết bị" required maxLength={200} value={form.name} onChange={(e) => set({ name: e.target.value })}
          placeholder="Máy rửa áp lực Lutian 3kW" />
        <TextField label="Nhóm" maxLength={100} value={form.category} onChange={(e) => set({ category: e.target.value })}
          placeholder="Máy rửa, máy hút bụi, máy pha..." />
        <TextField label="Số serial" maxLength={100} value={form.serialNumber} onChange={(e) => set({ serialNumber: e.target.value })} />
        <TextField label="Nhà cung cấp" maxLength={200} value={form.supplier} onChange={(e) => set({ supplier: e.target.value })} />
        <TextField label="Ngày mua" type="date" required max={today} value={form.purchasedOn}
          onChange={(e) => set({ purchasedOn: e.target.value })} />
        <MoneyField label="Giá mua" value={form.purchasePrice} onChange={(purchasePrice) => set({ purchasePrice })} />
        <MoneyField label="Giá trị thu hồi khi thanh lý" value={form.salvageValue} onChange={(salvageValue) => set({ salvageValue })} />
        <TextField label="Khấu hao trong (tháng)" type="number" required min={1} max={600} value={form.usefulMonths}
          onChange={(e) => set({ usefulMonths: e.target.value })} />
        <TextField label="Bảo hành đến" type="date" value={form.warrantyUntil} onChange={(e) => set({ warrantyUntil: e.target.value })} />
        {!asset && (
          <TextField label="Số giờ chạy hiện tại (đồng hồ máy)" type="number" min={0} step="0.1" value={form.openingRunHours}
            onChange={(e) => set({ openingRunHours: e.target.value })} placeholder="Bỏ trống nếu máy mới" />
        )}
        <TextField label="Ghi chú" maxLength={1000} value={form.note} onChange={(e) => set({ note: e.target.value })}
          className={asset ? 'col-span-2' : ''} />
        <div className="col-span-2"><FormError message={save.error?.message} /></div>
        <div className="col-span-2 flex justify-end gap-3">
          <Button type="button" variant="secondary" onClick={onClose}>Để sau</Button>
          <Button type="submit" busy={save.isPending}>{asset ? 'Lưu thiết bị' : 'Thêm thiết bị'}</Button>
        </div>
      </form>
    </Dialog>
  )
}
