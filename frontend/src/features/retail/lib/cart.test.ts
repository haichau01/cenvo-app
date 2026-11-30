import { describe, expect, it } from 'vitest'
import type { SaleProduct } from '@/lib/api/types'
import { addToCart, needsApproval, subtotal, toInvoiceInput, validateCart, type CartLine } from './cart'

const product = (over: Partial<SaleProduct>): SaleProduct => ({
  id: 'p', code: 'GD', name: 'Bình', unitName: 'cái', hasSerial: false, warrantyMonths: 0, branchPrice: 200_000,
  price: 200_000, groupPrice: null, ...over,
})
const bottle = product({ id: 'b' })
const cooker = product({ id: 'c', name: 'Nồi cơm', hasSerial: true, price: 1_000_000 })
const products = new Map([[bottle.id, bottle], [cooker.id, cooker]])

describe('cart', () => {
  it('adds units, and sets a serial product quantity from its serials', () => {
    let lines: CartLine[] = addToCart([], 'b')
    lines = addToCart(lines, 'b')
    lines = addToCart(lines, 'c', ['S1', 'S2'])
    expect(lines.map((l) => [l.productId, l.quantity])).toEqual([['b', 2], ['c', 2]])
    expect(subtotal(lines, products)).toBe(2_400_000)
  })

  it('asks for a manager above 10% off or when a price is typed', () => {
    const lines = addToCart([], 'b')
    expect(needsApproval(lines, products, 20_000)).toBe(false)
    expect(needsApproval(lines, products, 20_001)).toBe(true)
    expect(needsApproval([{ ...lines[0], priceOverride: 150_000 }], products, 0)).toBe(true)
  })

  it('refuses missing serials, overpayment and debt without a customer', () => {
    const missing: CartLine[] = [{ productId: 'c', quantity: 2, priceOverride: null, serials: ['S1'] }]
    expect(validateCart(missing, products, 2_000_000, 0, 'k')).toContain('serial')
    const ok = addToCart([], 'b')
    expect(validateCart(ok, products, 200_000, 200_001, null)).toContain('vượt')
    expect(validateCart(ok, products, 200_000, 100_000, null)).toContain('chọn khách')
    expect(validateCart(ok, products, 200_000, 100_000, 'k')).toBeNull()
  })

  it('sends only the funds used and no serial list for plain goods', () => {
    const input = toInvoiceInput(addToCart([], 'b'), null, 0, { cash: 200_000, bank: 0 }, ' ', null)
    expect(input.payments).toEqual([{ fund: 'Cash', amount: 200_000 }])
    expect(input.lines[0].serials).toBeNull()
    expect(input.note).toBeNull()
  })
})
