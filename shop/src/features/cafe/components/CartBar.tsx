import { ShoppingBag } from 'lucide-react'
import { Link } from 'react-router'
import { Money } from '@/components/Money'
import { cartCount, cartEstimate } from '@/lib/cart'
import { useCafeCart } from '@/lib/shopState'

/** Sticks above the bottom tabs while the cart has something: one tap to the checkout at `to`. */
export function CartBar({ cartKey, to }: { cartKey: string | undefined; to: string }) {
  const { lines } = useCafeCart(cartKey)
  if (lines.length === 0) return null
  return (
    <Link to={to}
      className="fixed inset-x-4 bottom-20 z-10 mx-auto flex h-14 max-w-[1048px] items-center gap-3 rounded-[10px] bg-(--module) px-4 font-semibold text-white shadow-[0_8px_24px_rgb(24_38_58/0.16)]">
      <ShoppingBag aria-hidden className="size-5" />
      <span className="flex-1">Xem giỏ · {cartCount(lines)} món</span>
      <Money value={cartEstimate(lines)} />
    </Link>
  )
}
