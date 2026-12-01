import { Money } from '@/components/cenvo/Money'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { toast } from '@/components/ui/toastStore'
import type { OnlineOrder, OnlineOrderLine } from '@/lib/api/types'
import { isManager } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { formatTime } from '@/lib/format'
import { useConfirmOnlineOrder, useMarkRefunded } from '../api'
import { STAGE_LABEL } from '../lib/inbox'

interface OnlineOrderCardProps {
  order: OnlineOrder
  onReject: (order: OnlineOrder) => void
}

/** One online order: who, what, how they pay, and the one action the cashier takes next. */
export function OnlineOrderCard({ order, onReject }: OnlineOrderCardProps) {
  return (
    <article className={`flex flex-col gap-3 rounded-(--radius-panel) border-l-4 bg-surface p-4
      ${order.status === 'AwaitingTransfer' || order.status === 'Pending' ? 'border-lane' : 'border-line'}`}>
      <header className="flex flex-wrap items-baseline justify-between gap-2">
        <div>
          {order.tableName && <p className="font-display text-block font-semibold">Gọi tại {order.tableName}</p>}
          <p className={order.tableName ? 'text-ink-muted' : 'font-display text-block font-semibold'}>{order.customerName}</p>
          {order.customerPhone && (
            <a href={`tel:${order.customerPhone}`} className="tabular-nums text-ink-muted underline-offset-2 hover:underline">
              {order.customerPhone}
            </a>
          )}
        </div>
        <div className="text-right text-caption text-ink-muted">
          <p className="tabular-nums">{order.code} · {formatTime(order.placedAt)}</p>
          <p className="font-medium text-ink">{STAGE_LABEL[order.stage]}</p>
        </div>
      </header>
      <ul className="flex flex-col gap-1">
        {order.lines.map((line, i) => <LineRow key={i} line={line} />)}
      </ul>
      {order.note && <p className="rounded-(--radius-control) bg-concrete px-3 py-2">Ghi chú: {order.note}</p>}
      <div className="flex items-baseline justify-between border-t border-line pt-2">
        <span className="text-ink-muted">{paymentLabel(order)}</span>
        <Money value={order.total} className="font-display text-block font-semibold" />
      </div>
      <OrderFacts order={order} />
      <Actions order={order} onReject={onReject} />
    </article>
  )
}

/** How the money comes in: by transfer, at the counter, or with the table's bill. */
function paymentLabel(order: OnlineOrder) {
  if (order.tableName) return 'Tính vào hóa đơn bàn'
  return order.payment === 'Transfer' ? 'Chuyển khoản' : 'Trả tại quầy'
}

function LineRow({ line }: { line: OnlineOrderLine }) {
  const extras = [...line.toppings.map((t) => (t.quantity > 1 ? `${t.name} ×${t.quantity}` : t.name)), line.note].filter(Boolean)
  return (
    <li className="flex justify-between gap-3">
      <span>
        <span className="font-semibold tabular-nums">{line.quantity}×</span> {line.name}
        {extras.length > 0 && <span className="block text-caption text-ink-muted">{extras.join(' · ')}</span>}
      </span>
      <Money value={line.amount} className="text-ink-muted" />
    </li>
  )
}

function OrderFacts({ order }: { order: OnlineOrder }) {
  const facts = [
    order.cafeOrderCode && `Hóa đơn ${order.cafeOrderCode}${order.confirmedByName ? ` · ${order.confirmedByName} nhận` : ''}`,
    order.rejectReason && `Lý do từ chối: ${order.rejectReason}`,
    order.refundedAt && `Đã hoàn tiền lúc ${formatTime(order.refundedAt)} · ${order.refundedByName}`,
  ].filter(Boolean)
  if (facts.length === 0) return null
  return <ul className="text-caption text-ink-muted">{facts.map((f) => <li key={f as string}>{f}</li>)}</ul>
}

/** The one button: the transfer arrived, the order is taken, or the table's items are approved. */
function confirmLabel(order: OnlineOrder) {
  if (order.tableName) return 'Duyệt món'
  return order.status === 'AwaitingTransfer' ? 'Đã nhận tiền' : 'Nhận đơn'
}

/** Toast after the one action, naming where the items went. */
function confirmedText(order: OnlineOrder) {
  if (order.tableName) return `Đã thêm món vào hóa đơn ${order.tableName}, gửi pha chế`
  return order.status === 'AwaitingTransfer' ? `Đã nhận tiền ${order.code}, gửi pha chế` : `Đã nhận ${order.code}, gửi pha chế`
}

function Actions({ order, onReject }: OnlineOrderCardProps) {
  const confirm = useConfirmOnlineOrder()
  const refunded = useMarkRefunded()
  const user = useSession()?.user

  if (order.refundDue && !order.refundedAt) {
    return (
      <div className="flex flex-col gap-2">
        <p className="rounded-(--radius-control) bg-lane px-3 py-2 font-medium text-ink">
          Khách đã chuyển <Money value={order.total} />, cần hoàn lại.
        </p>
        {user && isManager(user)
          ? <Button variant="secondary" busy={refunded.isPending} onClick={() => refunded.mutate(order.id)}>Đã hoàn tiền</Button>
          : <p className="text-caption text-ink-muted">Báo quản lý hoàn tiền từ tài khoản của quán.</p>}
        <FormError message={refunded.error?.message} />
      </div>
    )
  }
  if (order.status !== 'AwaitingTransfer' && order.status !== 'Pending') return null

  const isTransfer = order.status === 'AwaitingTransfer'
  const handleConfirm = () => confirm.mutate(order.id, {
    onSuccess: () => toast.success(confirmedText(order)),
  })
  return (
    <div className="flex flex-col gap-2">
      {isTransfer && (
        <p className="text-caption text-ink-muted">
          Mở app ngân hàng, tìm khoản <Money value={order.total} /> có nội dung <b>{order.code.replace(/[^A-Za-z0-9]/g, '')}</b>.
        </p>
      )}
      <div className="flex gap-2">
        <Button variant="secondary" onClick={() => onReject(order)}>Từ chối</Button>
        <Button className="flex-1" busy={confirm.isPending} onClick={handleConfirm}>
          {confirmLabel(order)}
        </Button>
      </div>
      <FormError message={confirm.error?.message} />
    </div>
  )
}
