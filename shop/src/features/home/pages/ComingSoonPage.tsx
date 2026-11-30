import { Link } from 'react-router'

/** Placeholder for sections built in later phases (S1+ in docs/STOREFRONT_PLAN.md). */
export function ComingSoonPage({ title }: { title: string }) {
  return (
    <div className="flex flex-col items-center gap-3 px-6 py-16 text-center">
      <h1 className="font-display text-screen font-semibold">{title}</h1>
      <p className="max-w-sm text-ink-muted">Phần này đang được chuẩn bị. Bạn quay lại sau ít hôm nhé.</p>
      <Link to="/" className="inline-flex min-h-12 items-center rounded-[6px] bg-(--module) px-5 font-medium text-white">
        Về trang chủ
      </Link>
    </div>
  )
}
