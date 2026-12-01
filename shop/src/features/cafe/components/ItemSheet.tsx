import { useState } from 'react'
import { Money } from '@/components/Money'
import { ProductImage } from '@/components/ProductImage'
import { Sheet } from '@/components/Sheet'
import { Stepper } from '@/components/Stepper'
import type { ShopMenuItem } from '@/lib/api/types'
import { MAX_LINE_QUANTITY, lineAmount, type CartLine } from '@/lib/cart'

const MAX_NOTE = 200

interface ItemSheetProps {
  item: ShopMenuItem | null
  toppings: ShopMenuItem[]
  onAdd: (line: CartLine) => void
  onClose: () => void
}

/** Pick toppings, how many and a note ("ít đá, ít ngọt"), then add to the cart. */
export function ItemSheet({ item, toppings, onAdd, onClose }: ItemSheetProps) {
  return (
    <Sheet open={item !== null} onClose={onClose} title={item?.name ?? ''}>
      {item && <ItemForm key={item.id} item={item} toppings={toppings} onAdd={(line) => { onAdd(line); onClose() }} />}
    </Sheet>
  )
}

function ItemForm({ item, toppings, onAdd }: { item: ShopMenuItem; toppings: ShopMenuItem[]; onAdd: (line: CartLine) => void }) {
  const [quantity, setQuantity] = useState(1)
  const [chosen, setChosen] = useState<string[]>([])
  const [note, setNote] = useState('')
  const line: CartLine = {
    productId: item.id, name: item.name, price: item.price, quantity, note,
    toppings: toppings.filter((t) => chosen.includes(t.id)).map((t) => ({ productId: t.id, name: t.name, price: t.price, quantity: 1 })),
  }
  const toggle = (id: string) => setChosen((ids) => (ids.includes(id) ? ids.filter((x) => x !== id) : [...ids, id]))

  return (
    <div className="flex flex-col gap-4 p-5">
      <div className="flex gap-3">
        <ProductImage name={item.name} imageUrl={item.imageUrl} ratio="square" width={96} className="w-24" />
        <div>
          <Money value={item.price} className="font-display text-lg font-semibold" />
          {item.description && <p className="mt-1 text-caption text-ink-muted">{item.description}</p>}
        </div>
      </div>
      {toppings.length > 0 && (
        <fieldset>
          <legend className="mb-1 font-medium">Thêm topping</legend>
          {toppings.map((t) => (
            <label key={t.id} className="flex min-h-12 items-center gap-3">
              <input type="checkbox" checked={chosen.includes(t.id)} onChange={() => toggle(t.id)} className="size-5 accent-(--module)" />
              <span className="flex-1">{t.name}</span>
              <span className="text-ink-muted">+<Money value={t.price} /></span>
            </label>
          ))}
        </fieldset>
      )}
      <label className="flex flex-col gap-1">
        <span className="font-medium">Ghi chú</span>
        <input value={note} maxLength={MAX_NOTE} placeholder="Ít đá, ít ngọt…" onChange={(e) => setNote(e.target.value)}
          className="h-12 rounded-[6px] border border-line px-3 text-base" />
      </label>
      <div className="flex items-center gap-3">
        <Stepper value={quantity} min={1} max={MAX_LINE_QUANTITY} label="Số ly" onChange={setQuantity} />
        <button type="button" onClick={() => onAdd(line)}
          className="flex h-12 flex-1 items-center justify-center gap-2 rounded-[6px] bg-(--module) px-4 font-semibold text-white">
          Thêm vào giỏ · <Money value={lineAmount(line)} />
        </button>
      </div>
    </div>
  )
}
