import { Check, Copy } from 'lucide-react'
import { useState } from 'react'
import { Money } from '@/components/Money'
import { QrCode } from '@/components/QrCode'
import type { TransferInfo } from '@/lib/api/types'

/** VietQR to scan with any banking app, and the same details typed out with copy buttons for paying by hand. */
export function TransferPanel({ transfer }: { transfer: TransferInfo }) {
  return (
    <section className="flex flex-col items-center gap-4 rounded-[10px] border-2 border-lane bg-surface p-4">
      <QrCode value={transfer.qrPayload} label={`Mã VietQR chuyển ${transfer.amount} đồng`} className="w-64 max-w-full" />
      <p className="text-center text-ink-muted">Mở app ngân hàng, chọn quét mã QR. Số tiền và nội dung đã điền sẵn.</p>
      <dl className="w-full divide-y divide-line">
        <Row label="Số tiền" display={<Money value={transfer.amount} className="font-display text-lg font-semibold" />} copy={String(transfer.amount)} />
        <Row label="Nội dung" display={<span className="font-semibold tracking-wide">{transfer.content}</span>} copy={transfer.content} />
        <Row label="Ngân hàng" display={transfer.bankName} />
        <Row label="Số tài khoản" display={<span className="tabular-nums">{transfer.accountNumber}</span>} copy={transfer.accountNumber} />
        <Row label="Chủ tài khoản" display={transfer.holderName} />
      </dl>
      <p className="text-caption text-ink-muted">Ghi đúng nội dung để quán nhận ra đơn của bạn.</p>
    </section>
  )
}

function Row({ label, display, copy }: { label: string; display: React.ReactNode; copy?: string }) {
  return (
    <div className="flex min-h-12 items-center justify-between gap-3 py-1">
      <dt className="text-ink-muted">{label}</dt>
      <dd className="flex items-center gap-1 text-right">
        {display}
        {copy && <CopyButton text={copy} label={label} />}
      </dd>
    </div>
  )
}

function CopyButton({ text, label }: { text: string; label: string }) {
  const [copied, setCopied] = useState(false)
  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(text)
      setCopied(true)
      setTimeout(() => setCopied(false), 1500)
    } catch {
      // clipboard blocked: the customer can still read the value
    }
  }
  return (
    <button type="button" onClick={() => void handleCopy()} aria-label={copied ? `Đã chép ${label.toLowerCase()}` : `Chép ${label.toLowerCase()}`}
      className="flex size-11 items-center justify-center rounded-full text-ink-muted active:bg-concrete">
      {copied ? <Check aria-hidden className="size-4 text-go" /> : <Copy aria-hidden className="size-4" />}
    </button>
  )
}
