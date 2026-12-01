import { ChevronLeft } from 'lucide-react'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { Field } from '@/components/Field'
import { Money } from '@/components/Money'
import { cartEstimate, toOrderLines } from '@/lib/cart'
import { cafeCart, customerInfo, rememberOrder, tableCartKey, useCafeCart } from '@/lib/shopState'
import { usePlaceTableOrder, useTable } from '../api'
import { CartLines } from '../components/CartLines'

/** The drinks the guests at a table picked: check them, then send them for the cashier to approve. */
export function TableCartPage() {
  const { branchId = '', token = '' } = useParams()
  const table = useTable(branchId, token)
  const cartKey = tableCartKey(token)
  const { lines, requestId } = useCafeCart(cartKey)
  const [name, setName] = useState(customerInfo.read().name)
  const place = usePlaceTableOrder(branchId, token)
  const navigate = useNavigate()
  const tableUrl = `/ca-phe/ban/${branchId}/${token}`

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    place.mutate(
      { clientRequestId: requestId, customerName: name.trim() || null, lines: toOrderLines(lines) },
      {
        onSuccess: (placed) => {
          if (name.trim()) customerInfo.update((info) => ({ ...info, name: name.trim() }))
          rememberOrder({ branchId, token: placed.trackingToken, code: placed.code, placedAt: new Date().toISOString(), tableUrl })
          cafeCart.clear(cartKey)
          void navigate(`/don/${branchId}/${placed.trackingToken}`, { replace: true })
        },
      },
    )
  }

  return (
    <div className="flex flex-col gap-4 pt-2">
      <Link to={tableUrl} className="flex min-h-11 items-center gap-1 self-start text-ink-muted">
        <ChevronLeft aria-hidden className="size-4" />
        Menu
      </Link>
      <h1 className="font-display text-screen font-semibold">Món gọi cho {table.data?.tableName ?? 'bàn'}</h1>
      {lines.length === 0
        ? (
          <div className="flex flex-col items-center gap-3 rounded-[10px] bg-surface px-6 py-10 text-center">
            <p className="text-ink-muted">Chưa chọn món nào.</p>
            <Link to={tableUrl} className="inline-flex min-h-12 items-center rounded-[6px] bg-(--module) px-5 font-medium text-white">Xem menu</Link>
          </div>
        )
        : (
          <form onSubmit={handleSubmit} className="flex flex-col gap-4">
            <CartLines cartKey={cartKey} lines={lines} />
            <section className="flex flex-col gap-3 rounded-[10px] bg-surface p-4">
              <Field label="Tên của bạn (không bắt buộc)" value={name} onChange={setName} autoComplete="name" maxLength={60} />
              <p className="text-caption text-ink-muted">Nhân viên xác nhận rồi mới pha. Món tính vào hóa đơn của bàn, thanh toán tại quầy.</p>
            </section>
            {place.error && <p role="alert" className="rounded-[10px] bg-surface p-3 text-stop">{place.error.message}</p>}
            <button type="submit" disabled={place.isPending}
              className="flex h-14 items-center justify-center gap-2 rounded-[6px] bg-(--module) text-lg font-semibold text-white disabled:opacity-60">
              {place.isPending ? 'Đang gửi…' : <>Gửi món cho quán · <Money value={cartEstimate(lines)} /></>}
            </button>
          </form>
        )}
    </div>
  )
}
