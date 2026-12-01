import { ChevronRight } from 'lucide-react'
import { Link } from 'react-router'
import { myOrders } from '@/lib/shopState'

const dateTime = new Intl.DateTimeFormat('vi-VN', {
  day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: 'Asia/Ho_Chi_Minh',
})

/** Orders placed from this phone (no account): each opens its live tracking page. */
export function MyOrdersPage() {
  const orders = myOrders.use()
  return (
    <div className="flex flex-col gap-4 pt-2">
      <h1 className="font-display text-screen font-semibold">Đơn của tôi</h1>
      {orders.length === 0
        ? (
          <div className="flex flex-col items-center gap-3 rounded-[10px] bg-surface px-6 py-10 text-center">
            <p className="text-ink-muted">Bạn chưa đặt đơn nào trên máy này.</p>
            <Link to="/ca-phe" className="inline-flex min-h-12 items-center rounded-[6px] bg-(--module) px-5 font-medium text-white">
              Xem menu cà phê
            </Link>
          </div>
        )
        : (
          <ul className="divide-y divide-line rounded-[10px] bg-surface">
            {orders.map((o) => (
              <li key={o.token}>
                <Link to={`/don/${o.branchId}/${o.token}`} className="flex min-h-14 items-center justify-between gap-3 px-4 active:bg-concrete">
                  <span>
                    <span className="block font-medium tabular-nums">{o.code}</span>
                    <span className="text-caption text-ink-muted">{dateTime.format(new Date(o.placedAt))}</span>
                  </span>
                  <ChevronRight aria-hidden className="size-5 text-ink-muted" />
                </Link>
              </li>
            ))}
          </ul>
        )}
      <p className="text-caption text-ink-muted">Danh sách lưu trên trình duyệt này. Đổi máy thì mở lại đường link đơn để xem.</p>
    </div>
  )
}
