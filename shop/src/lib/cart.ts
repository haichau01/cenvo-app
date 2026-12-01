import type { PlaceLineInput } from './api/types'

export interface CartTopping {
  productId: string
  name: string
  price: number
  quantity: number
}

/** A drink in the cart. Prices are what the menu showed; the server prices the order again when it is placed. */
export interface CartLine {
  productId: string
  name: string
  price: number
  quantity: number
  note: string
  toppings: CartTopping[]
}

export const MAX_LINE_QUANTITY = 20

/** Same drink, same toppings, same note → one line with a bigger quantity (like the POS). */
export function sameDrink(a: CartLine, b: CartLine): boolean {
  const toppings = (line: CartLine) => line.toppings.map((t) => `${t.productId}×${t.quantity}`).sort().join(',')
  return a.productId === b.productId && a.note.trim() === b.note.trim() && toppings(a) === toppings(b)
}

export function addLine(lines: readonly CartLine[], line: CartLine): CartLine[] {
  const index = lines.findIndex((l) => sameDrink(l, line))
  if (index < 0) return [...lines, line]
  return lines.map((l, i) => (i === index ? { ...l, quantity: Math.min(MAX_LINE_QUANTITY, l.quantity + line.quantity) } : l))
}

/** Quantity 0 removes the line. */
export function setQuantity(lines: readonly CartLine[], index: number, quantity: number): CartLine[] {
  if (quantity <= 0) return lines.filter((_, i) => i !== index)
  return lines.map((l, i) => (i === index ? { ...l, quantity: Math.min(MAX_LINE_QUANTITY, quantity) } : l))
}

/** One drink with its toppings, times the quantity — the same formula as the café bill. */
export function lineAmount(line: CartLine): number {
  return (line.price + line.toppings.reduce((sum, t) => sum + t.price * t.quantity, 0)) * line.quantity
}

/** Estimate shown before ordering ("tạm tính"); the amount to pay is the one the server returns. */
export function cartEstimate(lines: readonly CartLine[]): number {
  return lines.reduce((sum, line) => sum + lineAmount(line), 0)
}

export function cartCount(lines: readonly CartLine[]): number {
  return lines.reduce((sum, line) => sum + line.quantity, 0)
}

/** What the server needs: ids and quantities only, never prices. */
export function toOrderLines(lines: readonly CartLine[]): PlaceLineInput[] {
  return lines.map((l) => ({
    productId: l.productId,
    quantity: l.quantity,
    note: l.note.trim() || null,
    toppings: l.toppings.map((t) => ({ productId: t.productId, quantity: t.quantity })),
  }))
}
