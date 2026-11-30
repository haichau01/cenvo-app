import { useMemo, useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { AmountInput } from '@/components/ui/AmountInput'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { SaleProduct } from '@/lib/api/types'
import { searchBy } from '@/lib/search'
import { useGroupPrices, useSetGroupPrices } from '../api/money'

/** Fixed prices of one group. Empty = the branch selling price applies. Only changed rows are sent. */
export function GroupPriceTable({ groupId }: { groupId: string }) {
  const prices = useGroupPrices(groupId)
  const save = useSetGroupPrices()
  const [edits, setEdits] = useState<Record<string, number | null>>({})
  const [query, setQuery] = useState('')
  const rows = useMemo(() => {
    const all = prices.data ?? []
    return query.trim() ? searchBy(all, query, (p) => [p.name, p.code], 500) : all
  }, [prices.data, query])

  const changed = Object.entries(edits)
  const current = (p: SaleProduct) => (p.id in edits ? edits[p.id] : p.groupPrice) ?? null

  function handleSave() {
    save.mutate({ id: groupId, prices: changed.map(([productId, price]) => ({ productId, price })) }, {
      onSuccess: () => { setEdits({}); toast.success('Đã lưu bảng giá.') },
    })
  }

  return (
    <section className="flex flex-col gap-3">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <TextField label="Tìm hàng" className="w-72" value={query} onChange={(e) => setQuery(e.target.value)} />
        <Button busy={save.isPending} disabled={changed.length === 0} onClick={handleSave}>Lưu {changed.length || ''} giá</Button>
      </div>
      <FormError message={prices.error?.message ?? save.error?.message} />
      <div className="overflow-x-auto"><table className="w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
        <thead className="border-b border-line text-caption text-ink-muted">
          <tr>
            <th className="px-3 py-2 text-left font-medium">Sản phẩm</th>
            <th className="px-3 py-2 text-right font-medium">Giá bán lẻ</th>
            <th className="w-48 px-3 py-2 text-right font-medium">Giá nhóm</th>
            <th className="w-24" />
          </tr>
        </thead>
        <tbody className="divide-y divide-line">
          {rows.map((p) => (
            <tr key={p.id} className="h-12">
              <td className="px-3"><span className="text-ink-muted">{p.code}</span> · <span className="font-medium">{p.name}</span></td>
              <td className="px-3 text-right"><Money value={p.branchPrice} /></td>
              <td className="px-3">
                <AmountInput aria-label={`Giá nhóm ${p.name}`} placeholder="Theo giá lẻ" value={current(p) ?? 0}
                  onChange={(value) => setEdits({ ...edits, [p.id]: value || null })} />
              </td>
              <td className="px-2 text-right">
                {current(p) !== null && <Button variant="ghost" onClick={() => setEdits({ ...edits, [p.id]: null })}>Bỏ</Button>}
              </td>
            </tr>
          ))}
        </tbody>
      </table></div>
    </section>
  )
}
