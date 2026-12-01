import { describe, expect, it } from 'vitest'
import type { ShopMenuItem } from './api/types'
import { formatMonths, formatVndNumber } from './format'
import { menuSections } from './menu'

const item = (name: string, categoryName: string | null, isTopping = false): ShopMenuItem =>
  ({ id: name, name, price: 10000, categoryName, isTopping }) as ShopMenuItem

describe('menuSections', () => {
  it('keeps the server order of categories and items', () => {
    const sections = menuSections([item('Đen', 'Cà phê'), item('Trà đào', 'Trà'), item('Sữa', 'Cà phê')])
    expect(sections.map((s) => [s.name, s.items.map((i) => i.name)])).toEqual([
      ['Cà phê', ['Đen', 'Sữa']],
      ['Trà', ['Trà đào']],
    ])
  })

  it('leaves toppings out and puts items without a category under "Khác"', () => {
    const sections = menuSections([item('Trân châu', 'Topping', true), item('Bánh', null)])
    expect(sections).toEqual([{ name: 'Khác', items: [expect.objectContaining({ name: 'Bánh' })] }])
  })
})

describe('format', () => {
  it('writes VND with dot separators and no decimals', () => {
    expect(formatVndNumber(1290000)).toBe('1.290.000')
    expect(formatVndNumber(45000.4)).toBe('45.000')
  })

  it('says whole years in years', () => {
    expect(formatMonths(24)).toBe('2 năm')
    expect(formatMonths(18)).toBe('18 tháng')
  })
})
