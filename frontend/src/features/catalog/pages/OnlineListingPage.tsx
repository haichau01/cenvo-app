import { useState } from 'react'
import { useNavigate } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { controlClass } from '@/components/ui/fieldStyles'
import type { ProductDto } from '@/lib/api/types'
import { searchBy } from '@/lib/search'
import { useOnlineProducts, useSetOnlineListing, type OnlineKind } from '../api'
import { OnlineProductDialog } from '../components/OnlineProductDialog'
import { ProductThumb } from '../components/ProductThumb'

const TABS: { kind: OnlineKind; label: string }[] = [
  { kind: 'FinishedGood', label: 'Cà phê' },
  { kind: 'Merchandise', label: 'Gia dụng' },
]
const MAX_ROWS = 500

/** Manager: which products the customer shop shows, with their picture and description. */
export function OnlineListingPage() {
  const [kind, setKind] = useState<OnlineKind>('FinishedGood')
  const [query, setQuery] = useState('')
  const [editing, setEditing] = useState<ProductDto | null>(null)
  const navigate = useNavigate()
  const products = useOnlineProducts(kind)
  const active = (products.data ?? []).filter((p) => p.isActive)
  const rows = query.trim() ? searchBy(active, query, (p) => [p.name, p.code], MAX_ROWS) : active

  return (
    <>
      <PageHeader title="Bán online"
        description="Món và hàng hiện trên trang khách. Giá lấy theo giá bán của chi nhánh khách chọn."
        actions={<Button variant="secondary" onClick={() => navigate('/in/ma-qr-ban')}>In mã QR gọi món tại bàn</Button>} />
      <div role="tablist" aria-label="Loại hàng" className="mb-4 flex gap-1 border-b border-line">
        {TABS.map((tab) => (
          <button key={tab.kind} type="button" role="tab" aria-selected={tab.kind === kind} onClick={() => setKind(tab.kind)}
            className={`-mb-px h-11 border-b-2 px-4 font-semibold ${tab.kind === kind ? 'border-ink text-ink' : 'border-transparent text-ink-muted'}`}>
            {tab.label}
          </button>
        ))}
      </div>
      <input type="search" value={query} onChange={(e) => setQuery(e.target.value)} placeholder="Tìm theo tên hoặc mã"
        aria-label="Tìm sản phẩm" className={`${controlClass} mb-4 w-full max-w-sm`} />
      <FormError message={products.error?.message} />
      {products.isPending && <div className="h-64 animate-pulse rounded-(--radius-panel) bg-surface" aria-busy />}
      {products.data && rows.length === 0 && (
        <EmptyState title={query ? 'Không tìm thấy sản phẩm nào.' : 'Chưa có sản phẩm đang bán.'}
          description={query ? 'Thử tên hoặc mã khác.' : 'Thêm sản phẩm ở danh mục hàng hóa rồi quay lại đây.'} />
      )}
      {rows.length > 0 && <ProductTable rows={rows} onEdit={setEditing} />}
      <OnlineProductDialog product={editing} onClose={() => setEditing(null)} />
    </>
  )
}

function ProductTable({ rows, onEdit }: { rows: ProductDto[]; onEdit: (product: ProductDto) => void }) {
  return (
    <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
      <thead className="border-b border-line text-caption text-ink-muted">
        <tr>
          <th className="px-3 py-2 text-left font-medium">Sản phẩm</th>
          <th className="px-3 py-2 text-right font-medium">Giá chi nhánh</th>
          <th className="px-3 py-2 text-left font-medium">Trang khách</th>
          <th className="px-3 py-2"><span className="sr-only">Thao tác</span></th>
        </tr>
      </thead>
      <tbody className="divide-y divide-line">
        {rows.map((product) => <ProductRow key={product.id} product={product} onEdit={() => onEdit(product)} />)}
      </tbody>
    </table>
  )
}

function ProductRow({ product, onEdit }: { product: ProductDto; onEdit: () => void }) {
  const toggle = useSetOnlineListing()
  const handleToggle = (showOnline: boolean) =>
    toggle.mutate({ id: product.id, input: { showOnline, description: product.description } })

  return (
    <tr className="h-16">
      <td className="px-3 py-2">
        <div className="flex items-center gap-3">
          <ProductThumb name={product.name} imageUrl={product.imageUrl} />
          <div className="min-w-0">
            <p className="truncate font-medium">{product.name}</p>
            <p className="text-caption text-ink-muted">{product.code}{product.description ? '' : ' · chưa có mô tả'}</p>
          </div>
        </div>
      </td>
      <td data-label="Giá chi nhánh" className="px-3 py-2 text-right"><Money value={product.price} /></td>
      <td data-label="Trang khách" className="px-3 py-2">
        <label className="inline-flex min-h-12 items-center gap-2">
          <input type="checkbox" checked={product.showOnline} disabled={toggle.isPending}
            onChange={(e) => handleToggle(e.target.checked)} className="size-5 accent-ink" />
          <span className={`size-2 rounded-full ${product.showOnline ? 'bg-go' : 'bg-line'}`} aria-hidden />
          <span className={product.showOnline ? 'text-ink' : 'text-ink-muted'}>{product.showOnline ? 'Đang hiện' : 'Đang ẩn'}</span>
        </label>
        {toggle.error && <p className="text-caption text-stop">{toggle.error.message}</p>}
      </td>
      <td data-actions className="px-3 py-2 text-right">
        <Button variant="secondary" onClick={onEdit}>Ảnh & mô tả</Button>
      </td>
    </tr>
  )
}
