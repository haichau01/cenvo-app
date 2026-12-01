import { Link, useParams } from 'react-router'
import { Money } from '@/components/Money'
import { QueryState } from '@/components/QueryState'
import type { ShopOrder } from '@/lib/api/types'
import { myOrders } from '@/lib/shopState'
import { useCancelOrder, useOrder } from '../api'
import { TransferPanel } from '../components/TransferPanel'
import { TIMELINE, stageText, timelineStep } from '../lib/stage'

/** The customer's order: where it stands (refreshed on its own), how to pay, what they ordered. */
export function OrderPage() {
  const { branchId = '', token = '' } = useParams()
  const order = useOrder(branchId, token)

  return (
    <div className="flex flex-col gap-4 pt-2">
      <QueryState query={order} isEmpty={false} emptyText="">
        {order.data && <OrderDetail order={order.data} branchId={branchId} token={token} />}
      </QueryState>
    </div>
  )
}

function OrderDetail({ order, branchId, token }: { order: ShopOrder; branchId: string; token: string }) {
  const atTable = order.tableName != null
  const text = stageText(order.stage, atTable)
  const tableUrl = myOrders.use().find((o) => o.token === token)?.tableUrl
  return (
    <>
      <header>
        <p className="text-ink-muted tabular-nums">Đơn {order.code}{atTable && ` · ${order.tableName}`}</p>
        <h1 className="font-display text-screen font-semibold" aria-live="polite">{text.title}</h1>
        {text.next && <p className="mt-1">{text.next}</p>}
      </header>
      <Timeline order={order} atTable={atTable} />
      {order.transfer && <TransferPanel transfer={order.transfer} />}
      <RejectionNote order={order} />
      <OrderLines order={order} />
      {order.canCancel && <CancelButton branchId={branchId} token={token} />}
      {tableUrl && (
        <Link to={tableUrl} className="flex h-12 items-center justify-center rounded-[6px] bg-(--module) font-semibold text-white">
          Gọi thêm món
        </Link>
      )}
    </>
  )
}

function Timeline({ order, atTable }: { order: ShopOrder; atTable: boolean }) {
  if (order.stage === 'Rejected' || order.stage === 'Cancelled') return null
  const current = timelineStep(order.stage)
  return (
    <ol className="grid grid-cols-4 gap-1" aria-label="Tiến độ đơn">
      {TIMELINE.map((stage, i) => (
        <li key={stage} className="flex flex-col gap-1">
          <span className={`h-1.5 rounded-full ${i <= current ? 'bg-(--module)' : 'bg-line'}`} />
          <span className={`text-caption ${i === current ? 'font-semibold text-ink' : 'text-ink-muted'}`}>
            {stageText(stage, atTable).title}
          </span>
        </li>
      ))}
    </ol>
  )
}

function RejectionNote({ order }: { order: ShopOrder }) {
  if (order.stage !== 'Rejected') return null
  return (
    <div className="rounded-[10px] bg-surface p-4">
      {order.rejectReason && <p>Lý do: {order.rejectReason}</p>}
      {order.refundDue && !order.refunded && <p className="mt-1">Quán sẽ hoàn lại số tiền bạn đã chuyển. Cần hỗ trợ, gọi quán nhé.</p>}
      {order.refunded && <p className="mt-1">Quán đã hoàn tiền cho bạn.</p>}
    </div>
  )
}

function OrderLines({ order }: { order: ShopOrder }) {
  return (
    <section className="rounded-[10px] bg-surface p-4">
      <ul className="flex flex-col gap-2">
        {order.lines.map((line, i) => (
          <li key={i} className="flex justify-between gap-3">
            <span>
              <span className="font-semibold tabular-nums">{line.quantity}×</span> {line.name}
              {(line.toppings.length > 0 || line.note) && (
                <span className="block text-caption text-ink-muted">
                  {[...line.toppings.map((t) => t.name), line.note].filter(Boolean).join(' · ')}
                </span>
              )}
            </span>
            <Money value={line.amount} />
          </li>
        ))}
      </ul>
      <div className="mt-3 flex items-baseline justify-between border-t border-line pt-3">
        <span>{paymentText(order)}</span>
        <Money value={order.total} className="font-display text-block font-semibold" />
      </div>
    </section>
  )
}

function CancelButton({ branchId, token }: { branchId: string; token: string }) {
  const cancel = useCancelOrder(branchId, token)
  return (
    <div className="flex flex-col gap-2">
      <button type="button" disabled={cancel.isPending} onClick={() => cancel.mutate()}
        className="h-12 rounded-[6px] border border-line bg-surface font-medium text-stop">
        Hủy đơn
      </button>
      {cancel.error && <p role="alert" className="text-stop">{cancel.error.message}</p>}
    </div>
  )
}

function paymentText(order: ShopOrder) {
  if (order.tableName) return 'Thanh toán tại quầy khi ra về'
  return order.payment === 'Transfer' ? 'Chuyển khoản' : 'Trả tại quầy'
}
