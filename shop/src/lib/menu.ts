import type { ShopMenuItem } from './api/types'

export interface MenuSection {
  name: string
  items: ShopMenuItem[]
}

const UNCATEGORIZED = 'Khác'

/**
 * Groups the menu (already in menu order from the server) into sections, keeping that order.
 * Toppings are left out: they are shown once, separately, as add-ons.
 */
export function menuSections(items: readonly ShopMenuItem[]): MenuSection[] {
  const sections: MenuSection[] = []
  for (const item of items) {
    if (item.isTopping) continue
    const name = item.categoryName ?? UNCATEGORIZED
    const section = sections.find((s) => s.name === name)
    if (section) section.items.push(item)
    else sections.push({ name, items: [item] })
  }
  return sections
}
