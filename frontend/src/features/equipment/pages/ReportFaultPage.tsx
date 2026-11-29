import { useState } from 'react'
import { PhoneShell } from '@/components/cenvo/PhoneShell'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import { useAssetOptions } from '../api/assets'
import { useReportRepair } from '../api/works'

/** Any staff member, on the phone: a machine is broken → tell the manager right away. */
export function ReportFaultPage() {
  const assets = useAssetOptions()
  const report = useReportRepair()
  const [assetId, setAssetId] = useState('')
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [stopsMachine, setStopsMachine] = useState(false)

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    report.mutate({ assetId, title, description: description || null, stopsMachine }, {
      onSuccess: () => {
        toast.success('Đã báo hỏng cho quản lý')
        setAssetId(''); setTitle(''); setDescription(''); setStopsMachine(false)
      },
    })
  }

  return (
    <PhoneShell>
      <h1 className="font-display text-screen font-semibold">Báo hỏng thiết bị</h1>
      {assets.data?.length === 0 && <EmptyState title="Chi nhánh chưa khai báo thiết bị" description="Nhờ quản lý thêm máy ở màn Thiết bị." />}
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <SelectField label="Thiết bị" required value={assetId} onChange={setAssetId} placeholder="Chọn máy"
          options={(assets.data ?? []).map((a) => ({ value: a.id, label: `${a.name} (${a.code})` }))} />
        <TextField label="Hỏng gì" required maxLength={200} value={title} onChange={(e) => setTitle(e.target.value)}
          placeholder="Ví dụ: máy rửa không lên áp" />
        <TextField label="Mô tả thêm" maxLength={2000} value={description} onChange={(e) => setDescription(e.target.value)} />
        <label className="flex min-h-12 items-center gap-3">
          <input type="checkbox" checked={stopsMachine} onChange={(e) => setStopsMachine(e.target.checked)} className="size-6" />
          Máy không dùng được nữa
        </label>
        <FormError message={report.error?.message ?? assets.error?.message} />
        <Button type="submit" size="lg" busy={report.isPending} disabled={!assetId || !title.trim()}>Gửi báo hỏng</Button>
      </form>
    </PhoneShell>
  )
}
