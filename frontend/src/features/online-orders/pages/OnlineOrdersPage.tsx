import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { FormError } from '@/components/ui/FormError'
import type { OnlineOrder } from '@/lib/api/types'
import { useOnlineInbox } from '../api'
import { OnlineOrderCard } from '../components/OnlineOrderCard'
import { RejectDialog } from '../components/RejectDialog'
import { sortInbox } from '../lib/inbox'

/** Cashier: orders customers placed on the shop. New ones appear on their own (realtime). */
export function OnlineOrdersPage() {
  const inbox = useOnlineInbox()
  const [rejecting, setRejecting] = useState<OnlineOrder | null>(null)
  const { toAct, refunds, rest } = sortInbox(inbox.data ?? [])

  return (
    <div className="flex min-h-0 flex-1 flex-col gap-4 overflow-y-auto p-4 sm:p-6">
      <header>
        <h1 className="font-display text-screen font-semibold">Đơn online</h1>
        <p className="text-ink-muted">Khách đặt trước, lấy tại quầy. Nhận đơn là gửi pha chế ngay.</p>
      </header>
      <FormError message={inbox.error?.message} />
      {inbox.isPending && <div className="h-48 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {inbox.data && inbox.data.length === 0 && (
        <EmptyState title="Chưa có đơn online nào hôm nay." description="Đơn mới sẽ tự hiện ở đây khi khách đặt." />
      )}
      <Section title="Cần xử lý" orders={toAct} onReject={setRejecting} />
      <Section title="Cần hoàn tiền" orders={refunds} onReject={setRejecting} />
      <Section title="Trong ngày" orders={rest} onReject={setRejecting} />
      <RejectDialog order={rejecting} onClose={() => setRejecting(null)} />
    </div>
  )
}

function Section({ title, orders, onReject }: { title: string; orders: OnlineOrder[]; onReject: (order: OnlineOrder) => void }) {
  if (orders.length === 0) return null
  return (
    <section className="flex flex-col gap-2">
      <h2 className="font-display text-block font-semibold">{title} <span className="tabular-nums text-ink-muted">({orders.length})</span></h2>
      <div className="grid gap-3 lg:grid-cols-2 2xl:grid-cols-3">
        {orders.map((order) => <OnlineOrderCard key={order.id} order={order} onReject={onReject} />)}
      </div>
    </section>
  )
}
