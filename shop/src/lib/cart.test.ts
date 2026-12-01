import { describe, expect, it } from 'vitest'
import { addLine, cartCount, cartEstimate, setQuantity, toOrderLines, type CartLine } from './cart'

const latte = (extra: Partial<CartLine> = {}): CartLine => ({
  productId: 'latte', name: 'Latte', price: 45000, quantity: 1, note: '', toppings: [], ...extra,
})
const shot = { productId: 'shot', name: 'Shot', price: 10000, quantity: 1 }

describe('cart', () => {
  it('merges the same drink with the same toppings and note', () => {
    const lines = addLine(addLine([], latte({ toppings: [shot] })), latte({ quantity: 2, toppings: [shot] }))
    expect(lines).toHaveLength(1)
    expect(lines[0].quantity).toBe(3)
  })

  it('keeps drinks apart when toppings or note differ', () => {
    const lines = addLine(addLine([latte()], latte({ toppings: [shot] })), latte({ note: 'Ít đá' }))
    expect(lines).toHaveLength(3)
  })

  it('prices toppings per drink, like the café bill', () => {
    expect(cartEstimate([latte({ quantity: 2, toppings: [shot] })])).toBe(110000)
    expect(cartCount([latte({ quantity: 2 }), latte({ note: 'x' })])).toBe(3)
  })

  it('removes a line set to zero and caps quantity at 20', () => {
    expect(setQuantity([latte()], 0, 0)).toEqual([])
    expect(setQuantity([latte()], 0, 99)[0].quantity).toBe(20)
  })

  it('sends ids and quantities only, never prices', () => {
    expect(toOrderLines([latte({ note: '  ', toppings: [shot] })])).toEqual([
      { productId: 'latte', quantity: 1, note: null, toppings: [{ productId: 'shot', quantity: 1 }] },
    ])
  })
})
