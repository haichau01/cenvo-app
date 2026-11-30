import type { ApprovalCredentials, InvoiceInput, SaleProduct } from '@/lib/api/types'

/** One product in the cart. The price comes from the price list; `priceOverride` is a price the seller typed. */
export interface CartLine {
  productId: string
  quantity: number
  priceOverride: number | null
  /** Serial-tracked products: the picked units (quantity = their count). */
  serials: string[]
}

export interface Payments {
  cash: number
  bank: number
}

/** Same rule as the backend (Money.CashierMaxDiscountPercent): above 10% a manager approves. */
export const CASHIER_MAX_DISCOUNT_PERCENT = 10

export function unitPrice(line: CartLine, product: SaleProduct | undefined): number {
  return line.priceOverride ?? product?.price ?? 0
}

/** Display-only goods total; the server computes and stores the real amounts. */
export function subtotal(lines: CartLine[], products: Map<string, SaleProduct>): number {
  return lines.reduce((sum, line) => sum + Math.round(unitPrice(line, products.get(line.productId)) * line.quantity), 0)
}

export function needsApproval(lines: CartLine[], products: Map<string, SaleProduct>, discount: number): boolean {
  const changed = lines.some((line) => line.priceOverride !== null && line.priceOverride !== products.get(line.productId)?.price)
  return changed || discount * 100 > subtotal(lines, products) * CASHIER_MAX_DISCOUNT_PERCENT
}

/** Adds one unit, or the picked serials (a serial product's quantity follows its serials). */
export function addToCart(lines: CartLine[], productId: string, serials: string[] = []): CartLine[] {
  const existing = lines.find((line) => line.productId === productId)
  if (!existing) return [...lines, { productId, quantity: serials.length || 1, priceOverride: null, serials }]
  return lines.map((line) => line.productId !== productId ? line
    : serials.length > 0
      ? { ...line, serials, quantity: serials.length }
      : { ...line, quantity: line.quantity + 1 })
}

/** First problem the server would refuse, in Vietnamese; null when the cart looks fine. */
export function validateCart(lines: CartLine[], products: Map<string, SaleProduct>, total: number, paid: number,
  customerId: string | null): string | null {
  if (lines.length === 0) return 'Chưa có hàng. Chọn sản phẩm bên trái để thêm.'
  for (const line of lines) {
    const product = products.get(line.productId)
    if (!(line.quantity > 0)) return `Số lượng của “${product?.name}” phải lớn hơn 0.`
    if (product?.hasSerial && line.serials.length !== line.quantity) return `Chọn đủ serial cho “${product.name}”.`
  }
  if (paid > total) return 'Tiền thu vượt số phải trả — nhập đúng số tiền giữ lại (tiền thối không ghi sổ).'
  if (paid < total && !customerId) return 'Khách trả thiếu — chọn khách hàng để ghi nợ, hoặc thu đủ tiền.'
  return null
}

export function toInvoiceInput(lines: CartLine[], customerId: string | null, discount: number, payments: Payments,
  note: string, approval: ApprovalCredentials | null): InvoiceInput {
  return {
    customerId,
    discount,
    note: note.trim() || null,
    approval: approval ?? undefined,
    lines: lines.map((line) => ({
      productId: line.productId, quantity: line.quantity, unitPrice: line.priceOverride,
      serials: line.serials.length > 0 ? line.serials : null,
    })),
    payments: [
      ...(payments.cash > 0 ? [{ fund: 'Cash' as const, amount: payments.cash }] : []),
      ...(payments.bank > 0 ? [{ fund: 'Bank' as const, amount: payments.bank }] : []),
    ],
  }
}
