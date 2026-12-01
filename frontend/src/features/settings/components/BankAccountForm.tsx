import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import { apiFetch } from '@/lib/api/client'
import type { BankAccountInput, BankAccountSettings } from '@/lib/api/types'

const key = ['settings', 'bank-account'] as const
const PATH = '/api/app-settings/bank-account'

/** Owner: the chain's one receiving account. Customers see it in the VietQR when they pay an online order. */
export function BankAccountForm() {
  const account = useQuery({ queryKey: key, queryFn: () => apiFetch<BankAccountSettings>(PATH) })
  if (account.isError) return <FormError message={account.error.message} />
  if (!account.data) return null
  return <AccountForm key={account.data.number ?? 'none'} account={account.data} />
}

function AccountForm({ account }: { account: BankAccountSettings }) {
  const queryClient = useQueryClient()
  const [form, setForm] = useState<BankAccountInput>({
    bin: account.bin ?? '', number: account.number ?? '', holderName: account.holderName ?? '',
  })
  const onSuccess = (message: string) => () => {
    toast.success(message)
    void queryClient.invalidateQueries({ queryKey: key })
  }
  const save = useMutation({ mutationFn: (input: BankAccountInput) => apiFetch<void>(PATH, { method: 'PUT', body: input }), meta: { inlineError: true } })
  const remove = useMutation({ mutationFn: () => apiFetch<void>(PATH, { method: 'DELETE' }), meta: { inlineError: true } })

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate(form, { onSuccess: onSuccess('Đã lưu tài khoản nhận tiền') })
  }

  return (
    <form onSubmit={handleSubmit} className="flex max-w-xl flex-col gap-4 rounded-(--radius-panel) bg-surface p-6">
      <div>
        <h2 className="font-display text-lg font-semibold">Tài khoản nhận chuyển khoản</h2>
        <p className="text-ink-muted">
          Một tài khoản cho cả chuỗi. Khách đặt online sẽ quét mã VietQR chuyển vào đây.
          {!account.bin && ' Chưa có tài khoản thì khách chỉ chọn được trả tại quầy.'}
        </p>
      </div>
      <SelectField label="Ngân hàng" value={form.bin} placeholder="Chọn ngân hàng" required
        options={account.banks.map((b) => ({ value: b.bin, label: b.shortName }))}
        onChange={(bin) => setForm({ ...form, bin })} />
      <TextField label="Số tài khoản" value={form.number} inputMode="numeric" required maxLength={25}
        onChange={(e) => setForm({ ...form, number: e.target.value })} />
      <TextField label="Tên chủ tài khoản" value={form.holderName} required maxLength={50} placeholder="NGUYEN VAN A"
        onChange={(e) => setForm({ ...form, holderName: e.target.value })} />
      <p className="text-caption text-ink-muted">Sau khi lưu, đặt thử một đơn nhỏ và quét mã bằng app ngân hàng để chắc đúng tài khoản.</p>
      <FormError message={save.error?.message ?? remove.error?.message} />
      <div className="flex justify-end gap-3">
        {account.bin && (
          <Button type="button" variant="ghost" busy={remove.isPending}
            onClick={() => remove.mutate(undefined, { onSuccess: onSuccess('Đã tắt nhận chuyển khoản online') })}>
            Tắt nhận chuyển khoản
          </Button>
        )}
        <Button type="submit" busy={save.isPending}>Lưu tài khoản</Button>
      </div>
    </form>
  )
}
