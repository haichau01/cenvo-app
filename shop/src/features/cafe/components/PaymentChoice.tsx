import type { OnlinePayment } from '@/lib/api/types'

/** Pay at the counter, or by VietQR when the shop has a receiving account. */
export function PaymentChoice({ value, onChange, acceptsTransfer }: {
  value: OnlinePayment
  onChange: (payment: OnlinePayment) => void
  acceptsTransfer: boolean
}) {
  const choices: { value: OnlinePayment; label: string; hint: string }[] = [
    { value: 'AtCounter', label: 'Trả tại quầy', hint: 'Trả tiền mặt hoặc thẻ khi lấy món.' },
    ...(acceptsTransfer
      ? [{ value: 'Transfer' as const, label: 'Chuyển khoản VietQR', hint: 'Quét mã ngay sau khi đặt; quán xác nhận tiền rồi pha.' }]
      : []),
  ]
  return (
    <fieldset className="flex flex-col gap-2 rounded-[10px] bg-surface p-4">
      <legend className="sr-only">Cách trả tiền</legend>
      <p className="font-medium">Cách trả tiền</p>
      {choices.map((choice) => (
        <label key={choice.value} className="flex min-h-12 items-start gap-3 rounded-[6px] border border-line p-3 has-checked:border-(--module)">
          <input type="radio" name="payment" checked={value === choice.value} onChange={() => onChange(choice.value)}
            className="mt-1 size-5 accent-(--module)" />
          <span>
            <span className="block font-medium">{choice.label}</span>
            <span className="text-caption text-ink-muted">{choice.hint}</span>
          </span>
        </label>
      ))}
    </fieldset>
  )
}
