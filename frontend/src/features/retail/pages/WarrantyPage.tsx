import { useState } from 'react'
import { Link } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { WarrantyClaim, WarrantyLookup, WarrantyStatus } from '@/lib/api/types'
import { formatDate, formatShortDateTime } from '@/lib/format'
import { useDebounced } from '@/lib/useDebounced'
import { useCancelClaim, useClaimReady, useClaimReturned, useClaims, useWarrantyLookup } from '../api/warranty'
import { ClaimDialog } from '../components/ClaimDialog'
import { ReasonDialog } from '../components/ReasonDialog'
import { WARRANTY_STATUS } from '../lib/labels'

const STATUS_OPTIONS = (Object.keys(WARRANTY_STATUS) as WarrantyStatus[]).map((value) => ({ value, label: WARRANTY_STATUS[value].label }))

/** Look a sold unit up (serial, phone, invoice code), take it in, then mark it fixed and handed back. */
export function WarrantyPage() {
  const [q, setQ] = useState('')
  const lookup = useWarrantyLookup(useDebounced(q.trim()))
  const [status, setStatus] = useState('')
  const claims = useClaims(status as WarrantyStatus | '')
  const [receiving, setReceiving] = useState<WarrantyLookup | null>(null)

  return (
    <>
      <PageHeader title="Bảo hành" description="Tra máy đã bán theo serial, số điện thoại hoặc mã hóa đơn." />
      <TextField label="Tra cứu" placeholder="Quét serial, gõ SĐT hoặc mã hóa đơn" className="mb-3 w-full sm:w-96" value={q}
        onChange={(e) => setQ(e.target.value)} />
      <FormError message={lookup.error?.message} />
      {lookup.data?.length === 0 && <p className="mb-6 text-ink-muted">Không tìm thấy máy đã bán khớp “{q}”.</p>}
      {lookup.data && lookup.data.length > 0 && (
        <ul className="mb-8 flex flex-col divide-y divide-line rounded-(--radius-panel) bg-surface">
          {lookup.data.map((sold) => (
            <li key={sold.invoiceLineId} className="flex min-h-14 items-center gap-4 px-3 py-2 max-sm:flex-wrap max-sm:gap-2">
              <div className="min-w-0 flex-1 max-sm:basis-full">
                <p className="font-medium">{sold.productName} {sold.serials.length > 0 && <span className="tabular-nums text-ink-muted">· {sold.serials.join(', ')}</span>}</p>
                <p className="text-caption text-ink-muted">
                  <Link to={`/gia-dung/hoa-don/${sold.invoiceId}`} className="underline">{sold.invoiceCode}</Link> · {formatDate(sold.issuedAt)}
                  {' · '}{sold.customerName ?? 'Khách lẻ'} {sold.customerPhone}
                </p>
              </div>
              <StatusPill label={sold.inWarranty ? `Bảo hành đến ${formatDate(sold.warrantyUntil)}` : 'Hết bảo hành'} tone={sold.inWarranty ? 'go' : 'stop'} />
              <Button variant="secondary" onClick={() => setReceiving(sold)}>Nhận máy</Button>
            </li>
          ))}
        </ul>
      )}
      <div className="mb-3 flex flex-wrap items-end justify-between gap-3">
        <h2 className="font-display text-block font-semibold">Phiếu bảo hành</h2>
        <SelectField label="Trạng thái" value={status} onChange={setStatus} options={STATUS_OPTIONS} placeholder="Đang mở" className="w-56" />
      </div>
      <FormError message={claims.error?.message} />
      {claims.data?.length === 0 && <EmptyState title="Không có phiếu nào" description="Tra máy ở ô trên rồi bấm “Nhận máy” để lập phiếu." />}
      {claims.data && claims.data.length > 0 && <ClaimList claims={claims.data} />}
      {receiving && <ClaimDialog sold={receiving} onClose={() => setReceiving(null)} />}
    </>
  )
}

function ClaimList({ claims }: { claims: WarrantyClaim[] }) {
  const ready = useClaimReady()
  const returned = useClaimReturned()
  const cancel = useCancelClaim()
  const [action, setAction] = useState<{ claim: WarrantyClaim; kind: 'ready' | 'cancel' } | null>(null)
  return (
    <ul className="flex flex-col divide-y divide-line rounded-(--radius-panel) bg-surface">
      {claims.map((c) => (
        <li key={c.id} className="flex min-h-14 items-center gap-4 px-3 py-2 max-sm:flex-wrap max-sm:gap-2">
          <span className="font-display font-semibold tabular-nums">{c.code}</span>
          <div className="min-w-0 flex-1 max-sm:basis-full max-sm:order-1">
            <p className="font-medium">{c.productName} {c.serialNo && <span className="tabular-nums text-ink-muted">· {c.serialNo}</span>}</p>
            <p className="text-caption text-ink-muted">
              {formatShortDateTime(c.receivedAt)} · {c.customerName ?? 'Khách lẻ'} {c.customerPhone} · {c.problem}
              {!c.inWarranty && ' · hết bảo hành'}{c.resolution && ` · Xử lý: ${c.resolution}`}
            </p>
          </div>
          <StatusPill {...WARRANTY_STATUS[c.status]} />
          {c.status === 'Received' && <Button variant="secondary" onClick={() => setAction({ claim: c, kind: 'ready' })}>Xử lý xong</Button>}
          {c.status === 'Ready' && <Button variant="secondary" busy={returned.isPending} onClick={() => returned.mutate(c.id)}>Trả khách</Button>}
          {(c.status === 'Received' || c.status === 'Ready') && <Button variant="ghost" onClick={() => setAction({ claim: c, kind: 'cancel' })}>Hủy</Button>}
        </li>
      ))}
      {action?.kind === 'ready' && (
        <ReasonDialog title={`Xử lý xong ${action.claim.code}`} label="Kết quả xử lý" confirmLabel="Lưu kết quả" busy={ready.isPending}
          error={ready.error?.message} description="Ghi lại đã sửa gì hoặc đổi máy nào; khách đến lấy thì bấm “Trả khách”."
          onClose={() => setAction(null)} onConfirm={(resolution) => ready.mutate({ id: action.claim.id, resolution }, { onSuccess: () => setAction(null) })} />
      )}
      {action?.kind === 'cancel' && (
        <ReasonDialog title={`Hủy phiếu ${action.claim.code}`} confirmLabel="Hủy phiếu" busy={cancel.isPending} error={cancel.error?.message}
          description="Dùng khi nhận nhầm hoặc khách lấy máy về không sửa."
          onClose={() => setAction(null)} onConfirm={(reason) => cancel.mutate({ id: action.claim.id, reason }, { onSuccess: () => setAction(null) })} />
      )}
    </ul>
  )
}
