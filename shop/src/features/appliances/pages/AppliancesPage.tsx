import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { useCurrentBranch } from '@/features/branches/api'
import { Money } from '@/components/Money'
import { ProductImage } from '@/components/ProductImage'
import { QueryState } from '@/components/QueryState'
import type { ShopCategory, ShopProduct } from '@/lib/api/types'
import { useDebounced } from '@/lib/useDebounced'
import { useProductCategories, useProducts } from '../api'
import { StockStatus } from '../StockStatus'

/** Appliance catalog of the chosen branch. Search and category live in the URL, so "back" from a product keeps them. */
export function AppliancesPage() {
  const branch = useCurrentBranch()
  const [params, setParams] = useSearchParams()
  const categoryId = params.get('nhom')
  const [text, setText] = useState(params.get('q') ?? '')
  const search = useDebounced(text.trim())
  const products = useProducts(branch?.id, categoryId, search)
  const categories = useProductCategories(branch?.id)

  const update = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value)
      else next.delete(key)
    }
    setParams(next, { replace: true })
  }

  return (
    <div className="flex flex-col gap-4 pt-2">
      <h1 className="font-display text-screen font-semibold">Đồ gia dụng</h1>
      <input type="search" value={text} placeholder="Tìm nồi cơm, quạt, ấm…" aria-label="Tìm sản phẩm"
        onChange={(e) => { setText(e.target.value); update({ q: e.target.value.trim() || null }) }}
        className="h-12 rounded-[6px] border border-line bg-surface px-3 text-base" />
      <CategoryFilter categories={categories.data ?? []} selected={categoryId} onSelect={(id) => update({ nhom: id })} />
      <QueryState query={products} isEmpty={(products.data ?? []).length === 0}
        emptyText={search ? `Không có sản phẩm nào khớp "${search}".` : 'Chi nhánh chưa đưa sản phẩm nào lên.'}>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-4">
          {(products.data ?? []).map((p) => <ProductCard key={p.id} product={p} />)}
        </ul>
      </QueryState>
    </div>
  )
}

function CategoryFilter({ categories, selected, onSelect }: {
  categories: ShopCategory[]
  selected: string | null
  onSelect: (id: string | null) => void
}) {
  if (categories.length < 2) return null
  const options = [{ id: null, name: 'Tất cả' }, ...categories]
  return (
    <div role="group" aria-label="Nhóm hàng" className="-mx-4 flex gap-2 overflow-x-auto px-4">
      {options.map((c) => (
        <button key={c.id ?? 'all'} type="button" aria-pressed={c.id === selected} onClick={() => onSelect(c.id)}
          className="h-10 shrink-0 rounded-full border border-line bg-surface px-4 font-medium aria-pressed:border-ink aria-pressed:bg-ink aria-pressed:text-white">
          {c.name}
        </button>
      ))}
    </div>
  )
}

function ProductCard({ product }: { product: ShopProduct }) {
  return (
    <li>
      <Link to={`/gia-dung/${product.id}`} className="flex h-full flex-col gap-2 rounded-[10px] bg-surface p-2 active:bg-concrete">
        <ProductImage name={product.name} imageUrl={product.imageUrl} ratio="wide" width={240} className="w-full" />
        <span className="line-clamp-2 px-1 font-medium">{product.name}</span>
        <div className="mt-auto flex flex-col gap-0.5 px-1 pb-1">
          <Money value={product.price} className="font-display text-lg font-semibold" />
          <StockStatus stock={product.stock} />
        </div>
      </Link>
    </li>
  )
}
