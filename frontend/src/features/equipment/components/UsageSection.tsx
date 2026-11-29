import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { cellControlClass } from '@/components/ui/fieldStyles'
import { toast } from '@/components/ui/toastStore'
import type { AssetDetail } from '@/lib/api/types'
import { useSetUsages, useWashOfferings } from '../api/assets'

/** Which wash services run this machine, and for how many minutes per vehicle (added when the wash is completed). */
export function UsageSection({ asset }: { asset: AssetDetail }) {
  const offerings = useWashOfferings()
  const save = useSetUsages()
  const [minutes, setMinutes] = useState<Record<string, string>>(
    () => Object.fromEntries(asset.usages.map((u) => [u.offeringId, String(u.minutes)])))
  const canEdit = asset.status !== 'Retired'

  function handleSave() {
    const usages = Object.entries(minutes).filter(([, value]) => Number(value) > 0)
      .map(([offeringId, value]) => ({ offeringId, minutes: Number(value) }))
    save.mutate({ id: asset.id, usages }, { onSuccess: () => toast.success('Đã lưu dịch vụ dùng máy') })
  }

  return (
    <section className="flex flex-col gap-3 rounded-(--radius-panel) bg-surface p-4">
      <h2 className="font-display text-block font-semibold">Dịch vụ rửa xe dùng máy</h2>
      <p className="text-caption text-ink-muted">Số phút máy chạy cho mỗi xe. Bỏ trống nếu dịch vụ không dùng máy này.</p>
      <ul className="divide-y divide-line">
        {(offerings.data ?? []).filter((o) => o.isActive || minutes[o.id]).map((o) => (
          <li key={o.id} className="flex h-12 items-center gap-3">
            <span className="flex-1">{o.name}</span>
            <input aria-label={`Số phút cho ${o.name}`} type="number" min={0} max={600} disabled={!canEdit}
              className={`${cellControlClass} w-24 text-right`} value={minutes[o.id] ?? ''}
              onChange={(e) => setMinutes((current) => ({ ...current, [o.id]: e.target.value }))} />
            <span className="w-10 text-ink-muted">phút</span>
          </li>
        ))}
      </ul>
      <FormError message={save.error?.message ?? offerings.error?.message} />
      {canEdit && <Button variant="secondary" className="self-start" busy={save.isPending} onClick={handleSave}>Lưu dịch vụ dùng máy</Button>}
    </section>
  )
}
