import { useEffect, useState } from 'react'
import { useParams } from 'react-router'
import { QueryState } from '@/components/QueryState'
import type { ShopMenuItem } from '@/lib/api/types'
import { chooseBranch } from '@/lib/branch'
import { menuSections } from '@/lib/menu'
import { cafeCart, tableCartKey } from '@/lib/shopState'
import { useCafeMenu, useTable } from '../api'
import { CartBar } from '../components/CartBar'
import { ItemSheet } from '../components/ItemSheet'
import { MenuList } from '../components/MenuList'

/** /ca-phe/ban/:branchId/:token — opened from the QR on a table: the menu, and sending items for the cashier to approve. */
export function TablePage() {
  const { branchId = '', token = '' } = useParams()
  const table = useTable(branchId, token)
  const menu = useCafeMenu(branchId)
  const [picking, setPicking] = useState<ShopMenuItem | null>(null)
  const sections = menuSections(menu.data ?? [])
  const toppings = (menu.data ?? []).filter((item) => item.isTopping)

  // The guest is sitting in this branch: the header and other tabs follow it.
  useEffect(() => chooseBranch(branchId), [branchId])

  if (table.error) return <TableQrProblem message={table.error.message} />
  return (
    <div className="flex flex-col gap-6 pt-2 pb-16">
      <header>
        <p className="text-ink-muted">Gọi món tại bàn</p>
        <h1 className="font-display text-screen font-semibold">{table.data?.tableName ?? '…'}</h1>
        <p className="mt-1">Chọn món rồi gửi cho quán. Nhân viên xác nhận là pha ngay; thanh toán tại quầy khi ra về.</p>
      </header>
      <QueryState query={menu} isEmpty={sections.length === 0} emptyText="Quán chưa đưa món nào lên menu online.">
        <MenuList sections={sections} onPick={setPicking} />
      </QueryState>
      <ItemSheet item={picking} toppings={toppings} onClose={() => setPicking(null)}
        onAdd={(line) => cafeCart.add(tableCartKey(token), line)} />
      <CartBar cartKey={tableCartKey(token)} to={`/ca-phe/ban/${branchId}/${token}/gio-hang`} />
    </div>
  )
}

/** The QR was replaced (the previous guests paid) or is not one of ours. */
function TableQrProblem({ message }: { message: string }) {
  return (
    <div role="alert" className="mt-4 flex flex-col gap-2 rounded-[10px] bg-surface px-6 py-10 text-center">
      <p className="font-display text-block font-semibold">Không gọi món được bằng mã này</p>
      <p className="text-ink-muted">{message}</p>
    </div>
  )
}
