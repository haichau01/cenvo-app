import { ChevronLeft } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useCurrentBranch } from '@/features/branches/api'
import { Field } from '@/components/Field'
import { Money } from '@/components/Money'
import { Stepper } from '@/components/Stepper'
import type { OnlinePayment, ShopBranch } from '@/lib/api/types'
import { MAX_LINE_QUANTITY, cartEstimate, lineAmount, toOrderLines, type CartLine } from '@/lib/cart'
import { cafeCart, customerInfo, rememberOrder, useCafeCart } from '@/lib/shopState'
import { useCheckoutOptions, usePlaceCafeOrder } from '../api'
import { PaymentChoice } from '../components/PaymentChoice'

/** Review the cart, say who you are and how you pay, then place the order. */
export function CartPage() {
  const branch = useCurrentBranch()
  const { lines } = useCafeCart(branch?.id)

  return (
    <div className="flex flex-col gap-4 pt-2">
      <Link to="/ca-phe" className="flex min-h-11 items-center gap-1 self-start text-ink-muted">
        <ChevronLeft aria-hidden className="size-4" />
        Menu
      </Link>
      <h1 className="font-display text-screen font-semibold">Giỏ hàng</h1>
      {lines.length === 0 || !branch
        ? <EmptyCart />
        : (
          <>
            <CartLines branchId={branch.id} lines={lines} />
            <CheckoutForm branch={branch} lines={lines} />
          </>
        )}
    </div>
  )
}

function EmptyCart() {
  return (
    <div className="flex flex-col items-center gap-3 rounded-[10px] bg-surface px-6 py-10 text-center">
      <p className="text-ink-muted">Giỏ hàng đang trống.</p>
      <Link to="/ca-phe" className="inline-flex min-h-12 items-center rounded-[6px] bg-(--module) px-5 font-medium text-white">Xem menu</Link>
    </div>
  )
}

function CartLines({ branchId, lines }: { branchId: string; lines: CartLine[] }) {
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
                onChange={(quantity) => cafeCart.setQuantity(branchId, index, quantity)} />
            </div>
          </li>
        )
      })}
    </ul>
  )
}

function CheckoutForm({ branch, lines }: { branch: ShopBranch; lines: CartLine[] }) {
  const saved = customerInfo.read()
  const [name, setName] = useState(saved.name)
  const [phone, setPhone] = useState(saved.phone)
  const [note, setNote] = useState('')
  const [payment, setPayment] = useState<OnlinePayment>('AtCounter')
  const options = useCheckoutOptions()
  const place = usePlaceCafeOrder(branch.id)
  const navigate = useNavigate()
  const { requestId } = useCafeCart(branch.id)

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    place.mutate(
      { clientRequestId: requestId, customerName: name, phone, note: note.trim() || null, payment, lines: toOrderLines(lines) },
      {
        onSuccess: (placed) => {
          customerInfo.write({ name: name.trim(), phone: phone.trim() })
          rememberOrder({ branchId: branch.id, token: placed.trackingToken, code: placed.code, placedAt: new Date().toISOString() })
          cafeCart.clear(branch.id)
          void navigate(`/don/${branch.id}/${placed.trackingToken}`, { replace: true })
        },
      },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-4">
      <section className="flex flex-col gap-3 rounded-[10px] bg-surface p-4">
        <p>Lấy tại <b>{branch.name}</b>{branch.address && ` · ${branch.address}`}. Quán pha ngay khi nhận đơn.</p>
        <Field label="Tên của bạn" value={name} onChange={setName} autoComplete="name" maxLength={60} required />
        <Field label="Số điện thoại" value={phone} onChange={setPhone} autoComplete="tel" inputMode="tel" maxLength={15} required />
        <Field label="Ghi chú cho quán" value={note} onChange={setNote} maxLength={200} placeholder="Khoảng 15 phút nữa tôi đến…" />
      </section>
      <PaymentChoice value={payment} onChange={setPayment} acceptsTransfer={options.data?.acceptsTransfer ?? false} />
      {place.error && <p role="alert" className="rounded-[10px] bg-surface p-3 text-stop">{place.error.message}</p>}
      <button type="submit" disabled={place.isPending}
        className="flex h-14 items-center justify-center gap-2 rounded-[6px] bg-(--module) text-lg font-semibold text-white disabled:opacity-60">
        {place.isPending ? 'Đang gửi đơn…' : <>Đặt món · <Money value={cartEstimate(lines)} /></>}
      </button>
      <p className="text-caption text-ink-muted">Giá có thể thay đổi nếu quán vừa cập nhật menu; số tiền chính xác hiện sau khi đặt.</p>
    </form>
  )
}
