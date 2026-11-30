import type { ReactNode } from 'react'
import { Money } from '@/components/cenvo/Money'
import { AmountInput } from '@/components/ui/AmountInput'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import type { Payments } from '../lib/cart'

interface CheckoutPanelProps {
  subtotal: number
  discount: number
  payments: Payments
  error: string | null | undefined
  busy: boolean
  onDiscount: (discount: number) => void
  onPayments: (payments: Payments) => void
  onSubmit: () => void
}

/** Discount, money taken per fund, what stays owed, and the one primary action. Totals here are display only. */
export function CheckoutPanel({ subtotal, discount, payments, error, busy, onDiscount, onPayments, onSubmit }: CheckoutPanelProps) {
  const total = Math.max(subtotal - discount, 0)
  const paid = payments.cash + payments.bank
  const due = total - paid
  return (
    <div className="flex flex-col gap-3 border-t border-line pt-3">
      <Row label="Tiền hàng"><Money value={subtotal} /></Row>
      <Row label="Giảm giá"><div className="w-56 max-sm:w-48"><AmountInput aria-label="Giảm giá" value={discount} onChange={onDiscount} /></div></Row>
      <Row label="Tiền mặt">
        <div className="flex w-56 gap-2 max-sm:w-48">
          <Button variant="secondary" className="shrink-0 whitespace-nowrap" onClick={() => onPayments({ cash: Math.max(total - payments.bank, 0), bank: payments.bank })}>Thu đủ</Button>
          <div className="min-w-0 flex-1"><AmountInput aria-label="Tiền mặt" value={payments.cash} onChange={(cash) => onPayments({ ...payments, cash })} /></div>
        </div>
      </Row>
      <Row label="Chuyển khoản">
        <div className="w-56 max-sm:w-48"><AmountInput aria-label="Chuyển khoản" value={payments.bank} onChange={(bank) => onPayments({ ...payments, bank })} /></div>
      </Row>
      {due > 0 && <Row label="Ghi nợ"><Money value={due} className="font-semibold text-stop" /></Row>}
      <div className="flex items-baseline justify-between">
        <span className="font-display text-block font-semibold">Tổng cộng</span>
        <Money value={total} className="font-display text-amount font-bold" />
      </div>
      <FormError message={error} />
      <Button size="lg" busy={busy} onClick={onSubmit}>Lập hóa đơn</Button>
    </div>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex items-center justify-between gap-3">
      <span className="shrink-0 whitespace-nowrap text-ink-muted">{label}</span>
      {children}
    </div>
  )
}
