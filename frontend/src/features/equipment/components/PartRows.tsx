import { Button } from '@/components/ui/Button'
import { cellControlClass } from '@/components/ui/fieldStyles'
import { usePartProducts } from '../api/assets'
import { unitOptions, type PartRow } from '../lib/parts'

/** Spare parts taken from the branch stock; their moving-average cost is added to the job. */
export function PartRows({ rows, onChange }: { rows: PartRow[]; onChange: (rows: PartRow[]) => void }) {
  const products = usePartProducts().data ?? []
  const set = (index: number, changes: Partial<PartRow>) => onChange(rows.map((row, i) => (i === index ? { ...row, ...changes } : row)))

  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-2 text-sm font-medium">Phụ tùng lấy từ kho</legend>
      {rows.map((row, index) => {
        const product = products.find((item) => item.id === row.productId)
        return (
          <div key={index} className="grid grid-cols-[1fr_6rem_7rem_auto] items-center gap-2 max-sm:grid-cols-[1fr_1fr_auto] max-sm:*:first:col-span-3">
            <select aria-label="Phụ tùng" className={cellControlClass} value={row.productId}
              onChange={(event) => set(index, { productId: event.target.value, unitId: null })}>
              <option value="">Chọn hàng trong kho</option>
              {products.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select>
            <input aria-label="Số lượng" type="number" min={0} step="any" className={`${cellControlClass} text-right`} value={row.quantity}
              onChange={(event) => set(index, { quantity: Number(event.target.value) })} />
            <select aria-label="Đơn vị" className={cellControlClass} value={row.unitId ?? ''}
              onChange={(event) => set(index, { unitId: event.target.value || null })}>
              {unitOptions(product).map((unit) => <option key={unit.value} value={unit.value}>{unit.label}</option>)}
            </select>
            <Button variant="ghost" aria-label="Bỏ dòng" onClick={() => onChange(rows.filter((_, i) => i !== index))}>×</Button>
          </div>
        )
      })}
      <Button variant="secondary" className="self-start" onClick={() => onChange([...rows, { productId: '', unitId: null, quantity: 1 }])}>
        Thêm phụ tùng
      </Button>
    </fieldset>
  )
}
