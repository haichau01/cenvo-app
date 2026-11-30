import { PhoneCartBar } from '@/components/cenvo/PhoneCartBar'
import { useOrder } from '../api/orders'
import { orderTitle, totalQuantity } from '../lib/order'

/**
 * Phones: the selected bill's title, count and total under the menu. Reads the same cached order as the panel
 * (no extra request). Shown even when the bill was paid/cancelled elsewhere: the panel explains and leads back.
 */
export function PhoneBillBar({ orderId, onOpen }: { orderId: string; onOpen: () => void }) {
  const order = useOrder(orderId).data
  const open = order?.status === 'Open' ? order : null
  if (!open) return <PhoneCartBar title="Hóa đơn" onOpen={onOpen} />
  return <PhoneCartBar title={orderTitle(open)} detail={`${totalQuantity(open)} món`} total={open.total} onOpen={onOpen} />
}
