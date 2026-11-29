import type { PartInput, ProductDto } from '@/lib/api/types'

export interface PartRow {
  productId: string
  unitId: string | null
  quantity: number
}

/** Complete rows only (a product and a positive quantity), in the API shape. */
export function toPartInputs(rows: PartRow[]): PartInput[] {
  return rows.filter((row) => row.productId && row.quantity > 0)
    .map((row) => ({ productId: row.productId, unitId: row.unitId, quantity: row.quantity }))
}

/** Base unit first (value "" = base unit), then the product's conversion units. */
export function unitOptions(product: ProductDto | undefined) {
  if (!product) return [{ value: '', label: '—' }]
  return [{ value: '', label: product.baseUnitName }, ...product.units.map((unit) => ({ value: unit.unitId, label: unit.unitName }))]
}
