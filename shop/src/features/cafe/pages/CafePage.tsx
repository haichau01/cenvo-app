import { useState } from 'react'
import { BranchCard } from '@/features/branches/BranchCard'
import { useCurrentBranch } from '@/features/branches/api'
import { QueryState } from '@/components/QueryState'
import type { ShopMenuItem } from '@/lib/api/types'
import { menuSections } from '@/lib/menu'
import { cafeCart } from '@/lib/shopState'
import { useCafeMenu } from '../api'
import { CartBar } from '../components/CartBar'
import { ItemSheet } from '../components/ItemSheet'
import { MenuList } from '../components/MenuList'

/** The café of the chosen branch: where it is, its menu at branch prices, and ordering ahead for pickup. */
export function CafePage() {
  const branch = useCurrentBranch()
  const menu = useCafeMenu(branch?.id)
  const [picking, setPicking] = useState<ShopMenuItem | null>(null)
  const sections = menuSections(menu.data ?? [])
  const toppings = (menu.data ?? []).filter((item) => item.isTopping)

  return (
    <div className="flex flex-col gap-6 pt-2 pb-16">
      <h1 className="font-display text-screen font-semibold">Menu cà phê</h1>
      {branch && <BranchCard branch={branch} />}
      <QueryState query={menu} isEmpty={sections.length === 0} emptyText="Quán chưa đưa món nào lên menu online.">
        <p className="text-ink-muted">Đặt trước, đến quán lấy không phải chờ. Chạm vào món để chọn.</p>
        <MenuList sections={sections} onPick={setPicking} />
      </QueryState>
      <ItemSheet item={picking} toppings={toppings} onClose={() => setPicking(null)}
        onAdd={(line) => branch && cafeCart.add(branch.id, line)} />
      <CartBar cartKey={branch?.id} to="/ca-phe/gio-hang" />
    </div>
  )
}
