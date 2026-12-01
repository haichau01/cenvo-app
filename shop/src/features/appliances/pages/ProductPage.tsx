import { ChevronLeft, ShieldCheck } from 'lucide-react'
import { Link, useParams } from 'react-router'
import { BranchCard } from '@/features/branches/BranchCard'
import { useCurrentBranch } from '@/features/branches/api'
import { Money } from '@/components/Money'
import { ProductImage } from '@/components/ProductImage'
import { QueryState } from '@/components/QueryState'
import type { ShopProductDetail } from '@/lib/api/types'
import { formatMonths } from '@/lib/format'
import { useProduct } from '../api'
import { StockStatus } from '../StockStatus'

/** One appliance: picture, branch price, stock, warranty, description and where to see it. */
export function ProductPage() {
  const { id = '' } = useParams()
  const branch = useCurrentBranch()
  const product = useProduct(branch?.id, id)

  return (
    <div className="flex flex-col gap-4 pt-2">
      <Link to=".." relative="path" className="flex min-h-11 items-center gap-1 self-start text-ink-muted">
        <ChevronLeft aria-hidden className="size-4" />
        Đồ gia dụng
      </Link>
      <QueryState query={product} isEmpty={false} emptyText="">
        {product.data && <ProductDetail product={product.data} />}
      </QueryState>
      {branch && (
        <>
          <p className="text-ink-muted">Xem và mua tại cửa hàng. Đặt hàng online sắp có.</p>
          <BranchCard branch={branch} />
        </>
      )}
    </div>
  )
}

function ProductDetail({ product }: { product: ShopProductDetail }) {
  return (
    <article className="grid gap-4 md:grid-cols-2">
      <ProductImage name={product.name} imageUrl={product.imageUrl} ratio="wide" width={540} className="w-full" />
      <div className="flex flex-col gap-3">
        {product.categoryName && <p className="text-caption text-ink-muted">{product.categoryName}</p>}
        <h1 className="font-display text-screen font-semibold">{product.name}</h1>
        <Money value={product.price} className="font-display text-[2rem] leading-none font-bold" />
        <StockStatus stock={product.stock} />
        {product.warrantyMonths > 0 && (
          <p className="flex items-center gap-2">
            <ShieldCheck aria-hidden className="size-5 text-ink-muted" />
            Bảo hành {formatMonths(product.warrantyMonths)}
          </p>
        )}
        {product.description && <p className="max-w-prose whitespace-pre-line">{product.description}</p>}
      </div>
    </article>
  )
}
