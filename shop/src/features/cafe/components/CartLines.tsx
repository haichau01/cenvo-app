import { Money } from '@/components/Money'
import { Stepper } from '@/components/Stepper'
import { MAX_LINE_QUANTITY, lineAmount, type CartLine } from '@/lib/cart'
import { cafeCart } from '@/lib/shopState'

/** The drinks in a cart with their amount; quantity 0 takes a drink out. */
export function CartLines({ cartKey, lines }: { cartKey: string; lines: CartLine[] }) {
  return (
    <ul className="divide-y divide-line rounded-[10px] bg-surface px-4">
      {lines.map((line, index) => {
        const extras = [...line.toppings.map((t) => t.name), line.note.trim()].filter(Boolean).join(' · ')
        return (
          <li key={index} className="flex flex-col gap-2 py-3">
            <div className="flex justify-between gap-3">
              <div className="min-w-0">
                <p className="font-medium">{line.name}</p>
                {extras && <p className="text-caption text-ink-muted">{extras}</p>}
              </div>
              <Money value={lineAmount(line)} className="font-medium" />
            </div>
            <div className="self-start">
              <Stepper value={line.quantity} min={0} max={MAX_LINE_QUANTITY} label={`Số ly ${line.name}`}
                onChange={(quantity) => cafeCart.setQuantity(cartKey, index, quantity)} />
            </div>
          </li>
        )
      })}
    </ul>
  )
}
