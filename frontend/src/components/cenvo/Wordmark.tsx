import { useBrand } from '@/lib/appSettings'

/**
 * Brand set by the owner in Thiết lập: uploaded logo (or the two module stripes — Robusta brown = cafe,
 * foam blue = car wash) + app name.
 */
export function Wordmark({ tone = 'ink', size = 'md' }: { tone?: 'ink' | 'light'; size?: 'md' | 'lg' }) {
  const { name, logoUrl } = useBrand()
  const text = tone === 'light' ? 'text-white' : 'text-ink'
  const big = size === 'lg'
  return (
    <span className={`inline-flex min-w-0 items-center gap-2.5 ${text}`}>
      {logoUrl
        ? <img src={logoUrl} alt="" className={`shrink-0 object-contain ${big ? 'h-12 max-w-24' : 'h-8 max-w-16'}`} />
        : (
          <span aria-hidden className={`flex shrink-0 gap-1 ${big ? 'h-9' : 'h-6'}`}>
            <span className={`${big ? 'w-1.5' : 'w-1'} rounded-full bg-robusta-bright`} />
            <span className={`${big ? 'w-1.5' : 'w-1'} rounded-full bg-foam-bright`} />
          </span>
        )}
      <span className={`truncate font-display font-bold tracking-[0.01em] ${big ? 'text-[2.5rem] leading-none' : 'text-2xl leading-none'}`}>
        {name}
      </span>
    </span>
  )
}
