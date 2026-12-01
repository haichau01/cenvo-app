/** Square product picture; without one, the name's first letter (never a stock illustration). */
export function ProductThumb({ name, imageUrl, size = 48 }: { name: string; imageUrl?: string | null; size?: number }) {
  const box = { width: size, height: size }
  if (imageUrl) {
    return <img src={imageUrl} alt="" width={size} height={size} loading="lazy" decoding="async"
      style={box} className="shrink-0 rounded-(--radius-panel) bg-concrete object-cover" />
  }
  return (
    <span aria-hidden style={box}
      className="flex shrink-0 items-center justify-center rounded-(--radius-panel) bg-concrete font-display text-xl font-bold text-ink-muted">
      {name.trim().charAt(0).toUpperCase()}
    </span>
  )
}
