interface ProductImageProps {
  name: string
  imageUrl?: string | null
  /** Café items are square, appliances 4:3 (storefront.md). */
  ratio: 'square' | 'wide'
  /** Rendered width in px, for the browser to reserve space before the image loads. */
  width: number
  className?: string
}

/** Product picture with a fixed ratio (no layout jump); without one, the first letter in the section colour. */
export function ProductImage({ name, imageUrl, ratio, width, className = '' }: ProductImageProps) {
  const height = ratio === 'square' ? width : Math.round((width * 3) / 4)
  const box = `${ratio === 'square' ? 'aspect-square' : 'aspect-[4/3]'} shrink-0 rounded-[10px] ${className}`
  if (imageUrl) {
    return <img src={imageUrl} alt="" width={width} height={height} loading="lazy" decoding="async" className={`${box} bg-surface object-cover`} />
  }
  return (
    <span aria-hidden className={`${box} flex items-center justify-center bg-line/40 font-display text-2xl font-bold text-(--module)`}>
      {name.trim().charAt(0).toUpperCase()}
    </span>
  )
}
