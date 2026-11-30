import { useState } from 'react'
import { Link } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import type { CashEntryDto, CashFund, FundSummary } from '@/lib/api/types'
import { formatShortDateTime, vnDate } from '@/lib/format'
import { useCancelEntry, useCashbook } from '../api/money'
import { EntryDialog } from '../components/EntryDialog'
import { ReasonDialog } from '../components/ReasonDialog'
import { CASH_CATEGORY, DOC_STATUS, FUND, FUND_OPTIONS } from '../lib/labels'

/** Managers: the appliance money book — fund balances for the period and every receipt / payment. */
export function CashbookPage() {
  const [today] = useState(() => vnDate(Date.now()))
  const [from, setFrom] = useState(today)
  const [to, setTo] = useState(today)
  const [fund, setFund] = useState('')
  const book = useCashbook({ from, to, fund: (fund || undefined) as CashFund | undefined })
  const [adding, setAdding] = useState(false)
  const [cancelling, setCancelling] = useState<CashEntryDto | null>(null)
  const cancel = useCancelEntry()

  return (
    <>
      <PageHeader title="Sổ quỹ gia dụng" description="Tiền mặt và ngân hàng của quầy gia dụng, tách khỏi ca thu ngân cà phê."
        actions={<Button onClick={() => setAdding(true)}>Lập phiếu thu / chi</Button>} />
      <div className="mb-4 flex flex-wrap items-end gap-4">
        <TextField label="Từ ngày" type="date" value={from} max={to} onChange={(e) => setFrom(e.target.value)} />
        <TextField label="Đến ngày" type="date" value={to} min={from} max={today} onChange={(e) => setTo(e.target.value)} />
        <SelectField label="Quỹ" value={fund} onChange={setFund} options={FUND_OPTIONS} placeholder="Cả hai quỹ" className="w-48" />
      </div>
      <FormError message={book.error?.message} />
      {book.data && (
        <div className="mb-6 grid grid-cols-2 gap-4 max-sm:grid-cols-1">
          {book.data.funds.map((f) => <FundCard key={f.fund} fund={f} />)}
        </div>
      )}
      {book.data?.entries.length === 0 && <EmptyState title="Không có phiếu nào trong kỳ" description="Bán hàng, thu nợ, trả hàng tự lập phiếu; thu chi khác thì lập tay." />}
      {book.data && book.data.entries.length > 0 && (
        <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
          <thead className="border-b border-line text-caption text-ink-muted">
            <tr>
              <th className="px-3 py-2 text-left font-medium">Phiếu</th>
              <th className="px-3 py-2 text-left font-medium">Giờ</th>
              <th className="px-3 py-2 text-left font-medium">Loại</th>
              <th className="px-3 py-2 text-left font-medium">Nội dung</th>
              <th className="px-3 py-2 text-left font-medium">Trạng thái</th>
              <th className="px-3 py-2 text-right font-medium">Số tiền</th>
              <th className="w-28" />
            </tr>
          </thead>
          <tbody className="divide-y divide-line">
            {book.data.entries.map((e) => (
              <tr key={e.id} className="h-12">
                <td className="whitespace-nowrap px-3 font-display font-semibold tabular-nums">{e.code}</td>
                <td data-label="Giờ" className="whitespace-nowrap px-3 tabular-nums">{formatShortDateTime(e.at)}</td>
                <td data-label="Loại" className="whitespace-nowrap px-3">{CASH_CATEGORY[e.category]} <span className="text-caption text-ink-muted">· {FUND[e.fund]}</span></td>
                <td data-label="Nội dung" className="px-3"><EntryText entry={e} /></td>
                <td data-label="Trạng thái" className="px-3"><StatusPill {...DOC_STATUS[e.status]} /></td>
                <td data-label="Số tiền" className="px-3 text-right"><Money value={e.direction === 'In' ? e.amount : -e.amount} className="font-semibold" /></td>
                <td data-actions className="px-2 text-right">
                  {e.status === 'Posted' && !e.refType && <Button variant="ghost" onClick={() => setCancelling(e)}>Hủy</Button>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      {adding && <EntryDialog onClose={() => setAdding(false)} />}
      {cancelling && (
        <ReasonDialog title={`Hủy phiếu ${cancelling.code}`} confirmLabel="Hủy phiếu" busy={cancel.isPending} error={cancel.error?.message}
          description="Phiếu thu nợ bị hủy thì số nợ quay lại các hóa đơn nó đã trả."
          onClose={() => setCancelling(null)} onConfirm={(reason) => cancel.mutate({ id: cancelling.id, reason }, { onSuccess: () => setCancelling(null) })} />
      )}
    </>
  )
}

function FundCard({ fund }: { fund: FundSummary }) {
  return (
    <section className="rounded-(--radius-panel) bg-surface p-4">
      <h2 className="font-display text-block font-semibold">{FUND[fund.fund]}</h2>
      <dl className="mt-2 grid grid-cols-4 gap-3 max-sm:grid-cols-2 text-sm">
        <div><dt className="text-ink-muted">Đầu kỳ</dt><dd><Money value={fund.opening} /></dd></div>
        <div><dt className="text-ink-muted">Thu</dt><dd><Money value={fund.in} className="text-go" /></dd></div>
        <div><dt className="text-ink-muted">Chi</dt><dd><Money value={-fund.out} /></dd></div>
        <div><dt className="text-ink-muted">Cuối kỳ</dt><dd><Money value={fund.closing} className="font-display text-block font-semibold" /></dd></div>
      </dl>
    </section>
  )
}

function EntryText({ entry }: { entry: CashEntryDto }) {
  const invoiceLink = entry.refType === 'RetailInvoice' && entry.refId
  return (
    <span>
      {entry.note}
      {entry.partnerName && <span className="text-ink-muted"> · {entry.partnerName}</span>}
      {invoiceLink && <Link to={`/gia-dung/hoa-don/${entry.refId}`} className="ml-2 underline">Xem hóa đơn</Link>}
      {entry.cancelReason && <span className="block text-caption text-stop">Hủy: {entry.cancelReason}</span>}
    </span>
  )
}
