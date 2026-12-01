import { addLine, setQuantity, type CartLine } from './cart'
import { localStore } from './localStore'

interface CafeCart {
  lines: CartLine[]
  /** One id per checkout: sending the same order twice (double tap, retry) returns the first one. */
  requestId: string
}

/** Carts per branch: prices and menu differ between branches. */
const carts = localStore<Record<string, CafeCart>>('cenvo-shop:cafe-cart', {})

const emptyCart = (): CafeCart => ({ lines: [], requestId: crypto.randomUUID() })

export function useCafeCart(branchId: string | undefined): CafeCart {
  const all = carts.use()
  return (branchId && all[branchId]) || EMPTY
}
const EMPTY: CafeCart = { lines: [], requestId: '' }

function change(branchId: string, edit: (cart: CafeCart) => CafeCart) {
  carts.update((all) => ({ ...all, [branchId]: edit(all[branchId] ?? emptyCart()) }))
}

export const cafeCart = {
  add: (branchId: string, line: CartLine) => change(branchId, (c) => ({ ...c, lines: addLine(c.lines, line) })),
  setQuantity: (branchId: string, index: number, quantity: number) =>
    change(branchId, (c) => ({ ...c, lines: setQuantity(c.lines, index, quantity) })),
  /** After a successful order: a fresh cart with a new request id. */
  clear: (branchId: string) => change(branchId, emptyCart),
}

/** Name and phone from the last order, so returning customers don't type them again. */
export const customerInfo = localStore<{ name: string; phone: string }>('cenvo-shop:customer', { name: '', phone: '' })

/** Orders placed from this browser (no account needed): the link to each is all a customer needs. */
export interface SavedOrder {
  branchId: string
  token: string
  code: string
  placedAt: string
}

const MAX_SAVED_ORDERS = 20

export const myOrders = localStore<SavedOrder[]>('cenvo-shop:orders', [])

export function rememberOrder(order: SavedOrder) {
  myOrders.update((orders) => [order, ...orders.filter((o) => o.token !== order.token)].slice(0, MAX_SAVED_ORDERS))
}
