import { MapPin, Phone } from 'lucide-react'
import type { ShopBranch } from '@/lib/api/types'

/** Where the shop is and how to call it: address opens the map app, phone dials. */
export function BranchCard({ branch }: { branch: ShopBranch }) {
  const mapUrl = branch.address
    ? `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(`${branch.name}, ${branch.address}`)}`
    : null
  return (
    <section aria-label="Thông tin quán" className="flex flex-col gap-1 rounded-[10px] bg-surface p-4">
      <h2 className="font-display text-block font-semibold">{branch.name}</h2>
      {mapUrl && (
        <a href={mapUrl} target="_blank" rel="noreferrer" className="flex min-h-11 items-center gap-2 text-ink underline-offset-2 hover:underline">
          <MapPin aria-hidden className="size-4 shrink-0 text-ink-muted" />
          {branch.address}
        </a>
      )}
      {branch.phone && (
        <a href={`tel:${branch.phone}`} className="flex min-h-11 items-center gap-2 text-ink underline-offset-2 hover:underline">
          <Phone aria-hidden className="size-4 shrink-0 text-ink-muted" />
          <span className="tabular-nums">{branch.phone}</span>
        </a>
      )}
    </section>
  )
}
