import { Plus } from 'lucide-react'
import { useState } from 'react'
import { BranchCard } from '@/features/branches/BranchCard'
import { useCurrentBranch } from '@/features/branches/api'
import { Money } from '@/components/Money'
import { ProductImage } from '@/components/ProductImage'
import { QueryState } from '@/components/QueryState'
import type { ShopMenuItem } from '@/lib/api/types'
import { menuSections, type MenuSection } from '@/lib/menu'
import { cafeCart } from '@/lib/shopState'
import { useCafeMenu } from '../api'
import { CartBar } from '../components/CartBar'
import { ItemSheet } from '../components/ItemSheet'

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
        <CategoryChips sections={sections} />
        {sections.map((section) => <MenuSectionList key={section.name} section={section} onPick={setPicking} />)}
      </QueryState>
      <ItemSheet item={picking} toppings={toppings} onClose={() => setPicking(null)}
        onAdd={(line) => branch && cafeCart.add(branch.id, line)} />
      <CartBar branchId={branch?.id} />
    </div>
  )
}

const sectionId = (name: string) => `nhom-${encodeURIComponent(name)}`

/** Jump links to each category; sticks under the header while scrolling. */
function CategoryChips({ sections }: { sections: MenuSection[] }) {
  if (sections.length < 2) return null
  return (
    <nav aria-label="Nhóm món" className="sticky top-12 z-[5] -mx-4 flex gap-2 overflow-x-auto bg-concrete/95 px-4 py-2 backdrop-blur">
      {sections.map((s) => (
        <a key={s.name} href={`#${sectionId(s.name)}`}
          className="flex h-10 shrink-0 items-center rounded-full border border-line bg-surface px-4 font-medium">
          {s.name}
        </a>
      ))}
    </nav>
  )
}

function MenuSectionList({ section, onPick }: { section: MenuSection; onPick: (item: ShopMenuItem) => void }) {
  return (
    <section id={sectionId(section.name)} className="scroll-mt-28">
      <h2 className="mb-2 font-display text-block font-semibold">{section.name}</h2>
      <ul className="grid gap-2 sm:grid-cols-2">
        {section.items.map((item) => <MenuItemRow key={item.id} item={item} onPick={() => onPick(item)} />)}
      </ul>
    </section>
  )
}

function MenuItemRow({ item, onPick }: { item: ShopMenuItem; onPick: () => void }) {
  return (
    <li>
      <button type="button" onClick={onPick} className="flex w-full gap-3 rounded-[10px] bg-surface p-3 text-left active:bg-concrete">
        <ProductImage name={item.name} imageUrl={item.imageUrl} ratio="square" width={80} className="w-20" />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="font-medium">{item.name}</span>
          {item.description && <span className="line-clamp-2 text-caption text-ink-muted">{item.description}</span>}
          <span className="mt-auto flex items-end justify-between pt-1">
            <Money value={item.price} className="font-display text-lg font-semibold" />
            <span aria-hidden className="flex size-9 items-center justify-center rounded-full bg-(--module) text-white">
              <Plus className="size-5" />
            </span>
          </span>
        </span>
      </button>
    </li>
  )
}
