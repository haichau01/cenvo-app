import { useId, useRef, useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { toast } from '@/components/ui/toastStore'
import type { ProductDto } from '@/lib/api/types'
import { useRemoveProductImage, useSetOnlineListing, useUploadProductImage } from '../api'
import { ProductThumb } from './ProductThumb'

/** Matches Product.MaxDescriptionLength on the server. */
const MAX_DESCRIPTION = 1000

interface OnlineProductDialogProps {
  product: ProductDto | null
  onClose: () => void
}

/** What customers see of one product: shown or hidden, picture, description. */
export function OnlineProductDialog({ product, onClose }: OnlineProductDialogProps) {
  return (
    <Dialog open={product !== null} onClose={onClose} title={product?.name ?? ''}>
      {product && <ListingForm key={product.id} product={product} onDone={onClose} />}
    </Dialog>
  )
}

function ListingForm({ product, onDone }: { product: ProductDto; onDone: () => void }) {
  const [showOnline, setShowOnline] = useState(product.showOnline)
  const [description, setDescription] = useState(product.description ?? '')
  const save = useSetOnlineListing()
  const descriptionId = useId()

  const handleSave = () =>
    save.mutate({ id: product.id, input: { showOnline, description } }, {
      onSuccess: () => {
        toast.success(`Đã lưu ${product.name}`)
        onDone()
      },
    })

  return (
    <div className="flex flex-col gap-5 p-6">
      <ImageField product={product} />
      <label className="flex min-h-12 items-center gap-3">
        <input type="checkbox" checked={showOnline} onChange={(e) => setShowOnline(e.target.checked)} className="size-5 accent-ink" />
        <span>Hiện trên trang khách</span>
      </label>
      <div className="flex flex-col gap-1.5">
        <div className="flex items-baseline justify-between">
          <label htmlFor={descriptionId} className="text-sm font-medium text-ink">Mô tả cho khách</label>
          <span className="text-caption tabular-nums text-ink-muted">{description.length}/{MAX_DESCRIPTION}</span>
        </div>
        <textarea id={descriptionId} value={description} maxLength={MAX_DESCRIPTION} rows={4}
          placeholder="Hương vị, dung tích, thông số, cách dùng…" onChange={(e) => setDescription(e.target.value)}
          className="resize-y rounded-(--radius-control) border border-line bg-surface px-3 py-2 text-base text-ink outline-none
            focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-foam" />
      </div>
      <FormError message={save.error?.message} />
      <div className="flex justify-end gap-3">
        <Button variant="secondary" onClick={onDone}>Hủy</Button>
        <Button busy={save.isPending} onClick={handleSave}>Lưu</Button>
      </div>
    </div>
  )
}

/** Uploads straight away (the picture is its own action); shrunk in the browser to stay under 1 MB. */
function ImageField({ product }: { product: ProductDto }) {
  const [imageUrl, setImageUrl] = useState(product.imageUrl)
  const input = useRef<HTMLInputElement>(null)
  const upload = useUploadProductImage()
  const remove = useRemoveProductImage()

  const handleFile = (file: File | undefined) => {
    if (!file) return
    upload.mutate({ id: product.id, file }, { onSuccess: (image) => setImageUrl(image.imageUrl) })
  }

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-center gap-4">
        <ProductThumb name={product.name} imageUrl={imageUrl} size={96} />
        <div className="flex flex-wrap gap-2">
          <Button variant="secondary" busy={upload.isPending} onClick={() => input.current?.click()}>
            {imageUrl ? 'Đổi ảnh' : 'Tải ảnh lên'}
          </Button>
          {imageUrl && (
            <Button variant="ghost" busy={remove.isPending}
              onClick={() => remove.mutate(product.id, { onSuccess: () => setImageUrl(null) })}>
              Xóa ảnh
            </Button>
          )}
        </div>
        <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" hidden
          onChange={(e) => { handleFile(e.target.files?.[0]); e.target.value = '' }} />
      </div>
      <p className="text-caption text-ink-muted">Ảnh vuông, chụp rõ món/sản phẩm. Ảnh lớn được tự thu nhỏ trước khi tải lên.</p>
      <FormError message={upload.error?.message ?? remove.error?.message} />
    </div>
  )
}
