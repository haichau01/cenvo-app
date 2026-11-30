import type { ReactNode } from 'react'
import { Money } from '@/components/cenvo/Money'
import type { AssetDetail } from '@/lib/api/types'
import { formatDate } from '@/lib/format'
import { formatHours } from '../lib/labels'

/** Record + straight-line depreciation of a machine. */
export function AssetSummary({ asset }: { asset: AssetDetail }) {
  const d = asset.depreciation
  return (
    <section className="mb-6 grid grid-cols-[2fr_1fr] gap-6 max-md:grid-cols-1">
      <dl className="grid grid-cols-3 gap-4 max-sm:grid-cols-2 rounded-(--radius-panel) bg-surface p-4">
        <Item label="Nhóm">{asset.category ?? '—'}</Item>
        <Item label="Số serial">{asset.serialNumber ?? '—'}</Item>
        <Item label="Nhà cung cấp">{asset.supplier ?? '—'}</Item>
        <Item label="Ngày mua">{formatDate(asset.purchasedOn)}</Item>
        <Item label="Bảo hành đến">{asset.warrantyUntil ? formatDate(asset.warrantyUntil) : '—'}</Item>
        <Item label="Giờ chạy"><span className="tabular-nums">{formatHours(asset.runHours)}</span></Item>
        {asset.retiredOn && <Item label="Thanh lý">{formatDate(asset.retiredOn)} · {asset.retireReason}</Item>}
        {asset.note && <div className="col-span-3"><Item label="Ghi chú">{asset.note}</Item></div>}
      </dl>
      <dl className="flex flex-col gap-3 rounded-(--radius-panel) bg-surface p-4">
        <Row label="Giá mua"><Money value={asset.purchasePrice} /></Row>
        <Row label={`Khấu hao ${d.monthsElapsed}/${asset.usefulMonths} tháng`}><Money value={d.accumulated} /></Row>
        <Row label="Mỗi tháng"><Money value={d.monthly} /></Row>
        <div className="flex items-baseline justify-between border-t border-line pt-3">
          <dt className="font-medium">Giá trị còn lại</dt>
          <dd className="font-display text-block font-semibold"><Money value={d.bookValue} /></dd>
        </div>
      </dl>
    </section>
  )
}

function Item({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <dt className="text-caption text-ink-muted">{label}</dt>
      <dd className="mt-0.5">{children}</dd>
    </div>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex items-baseline justify-between">
      <dt className="text-ink-muted">{label}</dt>
      <dd>{children}</dd>
    </div>
  )
}
