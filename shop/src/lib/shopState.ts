import { addLine, setQuantity, type CartLine } from './cart'
import { localStore } from './localStore'

interface CafeCart {
  lines: CartLine[]
  /** One id per checkout: sending the same order twice (double tap, retry) returns the first one. */
  requestId: string
}

/** Carts per branch (prices and menu differ between branches), and one per table QR. */
const carts = localStore<Record<string, CafeCart>>('cenvo-shop:cafe-cart', {})

const emptyCart = (): CafeCart => ({ lines: [], requestId: crypto.randomUUID() })

export function useCafeCart(cartKey: string | undefined): CafeCart {
  const all = carts.use()
  return (cartKey && all[cartKey]) || EMPTY
}
const EMPTY: CafeCart = { lines: [], requestId: '' }

function change(cartKey: string, edit: (cart: CafeCart) => CafeCart) {
  carts.update((all) => ({ ...all, [cartKey]: edit(all[cartKey] ?? emptyCart()) }))
}

/** Cart of the guests at one table (keyed by its QR, so a new QR starts empty). */
export const tableCartKey = (qrToken: string) => `ban:${qrToken}`

export const cafeCart = {
  add: (cartKey: string, line: CartLine) => change(cartKey, (c) => ({ ...c, lines: addLine(c.lines, line) })),
  setQuantity: (cartKey: string, index: number, quantity: number) =>
    change(cartKey, (c) => ({ ...c, lines: setQuantity(c.lines, index, quantity) })),
  /** After a successful order: a fresh cart with a new request id. */
  clear: (cartKey: string) => change(cartKey, emptyCart),
}

/** Name and phone from the last order, so returning customers don't type them again. */
export const customerInfo = localStore<{ name: string; phone: string }>('cenvo-shop:customer', { name: '', phone: '' })

/** Orders placed from this browser (no account needed): the link to each is all a customer needs. */
export interface SavedOrder {
  branchId: string
  token: string
  code: string
  placedAt: string
  /** Ordered from a table QR: where to go back to order more. */
  tableUrl?: string
}

const MAX_SAVED_ORDERS = 20

export const myOrders = localStore<SavedOrder[]>('cenvo-shop:orders', [])

export function rememberOrder(order: SavedOrder) {
  myOrders.update((orders) => [order, ...orders.filter((o) => o.token !== order.token)].slice(0, MAX_SAVED_ORDERS))
}
