import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router'
import { PhoneCartBar } from '@/components/cenvo/PhoneCartBar'
import { toast } from '@/components/ui/toastStore'
import type { ApprovalCredentials, SaleProduct } from '@/lib/api/types'
import { isManager } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { useCreateInvoice, useCustomer, useSaleProducts } from '../api/sales'
import { ApprovalDialog } from '../components/ApprovalDialog'
import { CartLines } from '../components/CartLines'
import { CheckoutPanel } from '../components/CheckoutPanel'
import { CustomerPicker } from '../components/CustomerPicker'
import { ProductList } from '../components/ProductList'
import { SerialPickerDialog } from '../components/SerialPickerDialog'
import { addToCart, needsApproval, subtotal, toInvoiceInput, validateCart, type CartLine, type Payments } from '../lib/cart'

const NO_PAYMENT: Payments = { cash: 0, bank: 0 }

/** Appliance counter: pick goods (and their serials), the customer, take the money — the server prices and records it. */
export function SellPage() {
  const manager = isManager(useSession()!.user)
  const navigate = useNavigate()
  const [customerId, setCustomerId] = useState<string | null>(null)
  const customer = useCustomer(customerId).data
  const priceList = useSaleProducts(customer?.groupId ?? null)
  const products = useMemo(() => new Map((priceList.data ?? []).map((p) => [p.id, p])), [priceList.data])

  const [lines, setLines] = useState<CartLine[]>([])
  const [discount, setDiscount] = useState(0)
  const [payments, setPayments] = useState<Payments>(NO_PAYMENT)
  const [serialProductId, setSerialProductId] = useState<string | null>(null)
  const [approving, setApproving] = useState(false)
  const [checkError, setCheckError] = useState<string | null>(null)
  /** Phones: the bill covers the screen while open (it cannot sit beside the goods). */
  const [phoneCartOpen, setPhoneCartOpen] = useState(false)
  const create = useCreateInvoice()

  const goods = subtotal(lines, products)
  const total = Math.max(goods - discount, 0)
  const itemCount = lines.reduce((count, line) => count + line.quantity, 0)

  function handlePick(product: SaleProduct) {
    if (product.hasSerial) setSerialProductId(product.id)
    else setLines(addToCart(lines, product.id))
  }

  function handleSubmit(approval: ApprovalCredentials | null = null) {
    const problem = validateCart(lines, products, total, payments.cash + payments.bank, customerId)
    setCheckError(problem)
    if (problem) return
    if (!manager && !approval && needsApproval(lines, products, discount)) {
      setApproving(true)
      return
    }
    create.mutate(toInvoiceInput(lines, customerId, discount, payments, '', approval), {
      onSuccess: (id) => {
        toast.success('Đã lập hóa đơn.')
        navigate(`/gia-dung/hoa-don/${id}`)
      },
    })
  }

  const serialProduct = serialProductId ? products.get(serialProductId) : undefined
  return (
    // Fills the screen under the layout chrome: top bar + padding below 1024px, padding only on desktop.
    // Phones drop the bottom padding so the cart bar sits on the screen edge.
    <div className="grid h-[calc(100dvh-5.5rem)] grid-cols-[1fr_26rem] gap-6 max-sm:-mb-4 max-sm:h-[calc(100dvh-4.5rem)]
      max-sm:grid-cols-1 lg:h-[calc(100dvh-3rem)]">
      {/* grid-cols-1: an implicit auto column would grow to the cart bar's min-content and overflow the phone. */}
      <div className="grid min-h-0 min-w-0 grid-cols-1 grid-rows-[minmax(0,1fr)_auto]">
        <ProductList products={priceList.data ?? []} onPick={handlePick} />
        {lines.length > 0 && (
          <PhoneCartBar title="Hóa đơn bán hàng" detail={`${itemCount} sản phẩm`} total={total} onOpen={() => setPhoneCartOpen(true)} />
        )}
      </div>
      <aside className={`flex min-h-0 flex-col gap-3 rounded-(--radius-panel) border-l-4 border-ink bg-surface p-4 ${phoneCartOpen
        ? 'max-sm:fixed max-sm:inset-0 max-sm:z-40 max-sm:rounded-none max-sm:border-l-0 max-sm:pb-safe' : 'max-sm:hidden'}`}>
        <button type="button" onClick={() => setPhoneCartOpen(false)}
          className="-mt-2 flex h-12 shrink-0 items-center self-start font-medium sm:hidden">‹ Chọn thêm hàng</button>
        <h1 className="font-display text-block font-semibold">Hóa đơn bán hàng</h1>
        <CustomerPicker customer={customer} canSetCredit={manager} onChange={setCustomerId} />
        <div className="min-h-0 flex-1 overflow-y-auto">
          <CartLines lines={lines} products={products} onPickSerials={setSerialProductId}
            onRemove={(productId) => setLines(lines.filter((l) => l.productId !== productId))}
            onChange={(productId, patch) => setLines(lines.map((l) => l.productId === productId ? { ...l, ...patch } : l))} />
        </div>
        <CheckoutPanel subtotal={goods} discount={discount} payments={payments} busy={create.isPending}
          error={checkError ?? (approving ? null : create.error?.message)}
          onDiscount={setDiscount} onPayments={setPayments} onSubmit={() => handleSubmit()} />
      </aside>
      {serialProduct && (
        <SerialPickerDialog product={serialProduct} onClose={() => setSerialProductId(null)}
          selected={lines.find((l) => l.productId === serialProduct.id)?.serials ?? []}
          onConfirm={(serials) => { setLines(addToCart(lines, serialProduct.id, serials)); setSerialProductId(null) }} />
      )}
      {approving && (
        <ApprovalDialog busy={create.isPending} error={create.error?.message}
          onClose={() => { setApproving(false); create.reset() }} onApprove={(credentials) => handleSubmit(credentials)} />
      )}
    </div>
  )
}
