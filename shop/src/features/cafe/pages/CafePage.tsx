import { BranchCard } from '@/features/branches/BranchCard'
import { useCurrentBranch } from '@/features/branches/api'
import { Money } from '@/components/Money'
import { ProductImage } from '@/components/ProductImage'
import { QueryState } from '@/components/QueryState'
import type { ShopMenuItem } from '@/lib/api/types'
import { menuSections, type MenuSection } from '@/lib/menu'
import { useCafeMenu } from '../api'

/** The café of the chosen branch: where it is, and its menu with branch prices. Viewing only (ordering comes in S2). */
export function CafePage() {
  const branch = useCurrentBranch()
  const menu = useCafeMenu(branch?.id)
  const sections = menuSections(menu.data ?? [])
  const toppings = (menu.data ?? []).filter((item) => item.isTopping)

  return (
    <div className="flex flex-col gap-6 pt-2">
      <h1 className="font-display text-screen font-semibold">Menu cà phê</h1>
      {branch && <BranchCard branch={branch} />}
      <QueryState query={menu} isEmpty={sections.length === 0} emptyText="Quán chưa đưa món nào lên menu online.">
        <CategoryChips sections={sections} />
        {sections.map((section) => <MenuSectionList key={section.name} section={section} />)}
        {toppings.length > 0 && <ToppingList toppings={toppings} />}
      </QueryState>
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

function MenuSectionList({ section }: { section: MenuSection }) {
  return (
    <section id={sectionId(section.name)} className="scroll-mt-28">
      <h2 className="mb-2 font-display text-block font-semibold">{section.name}</h2>
      <ul className="grid gap-2 sm:grid-cols-2">
        {section.items.map((item) => <MenuItemRow key={item.id} item={item} />)}
      </ul>
    </section>
  )
}

function MenuItemRow({ item }: { item: ShopMenuItem }) {
  return (
    <li className="flex gap-3 rounded-[10px] bg-surface p-3">
      <ProductImage name={item.name} imageUrl={item.imageUrl} ratio="square" width={80} className="w-20" />
      <div className="flex min-w-0 flex-1 flex-col">
        <span className="font-medium">{item.name}</span>
        {item.description && <span className="line-clamp-2 text-caption text-ink-muted">{item.description}</span>}
        <Money value={item.price} className="mt-auto pt-1 font-display text-lg font-semibold" />
      </div>
    </li>
  )
}

function ToppingList({ toppings }: { toppings: ShopMenuItem[] }) {
  return (
    <section>
      <h2 className="mb-2 font-display text-block font-semibold">Thêm topping</h2>
      <ul className="divide-y divide-line rounded-[10px] bg-surface px-3">
        {toppings.map((t) => (
          <li key={t.id} className="flex min-h-12 items-center justify-between gap-3">
            <span>{t.name}</span>
            <span className="text-ink-muted">+<Money value={t.price} /></span>
          </li>
        ))}
      </ul>
    </section>
  )
}
