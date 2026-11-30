import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import type { ApprovalCredentials } from '@/lib/api/types'

interface ApprovalDialogProps {
  busy: boolean
  error: string | undefined
  onApprove: (credentials: ApprovalCredentials) => void
  onClose: () => void
}

/** A manager types their own account on the seller's device to approve a changed price or a discount above 10%. */
export function ApprovalDialog({ busy, error, onApprove, onClose }: ApprovalDialogProps) {
  const [value, setValue] = useState({ userName: '', password: '' })
  return (
    <Dialog open onClose={onClose} title="Quản lý duyệt giá"
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={busy} disabled={!value.userName || !value.password} onClick={() => onApprove(value)}>Duyệt và lập hóa đơn</Button>
      </>}>
      <p className="mb-4 text-ink-muted">Hóa đơn có giá sửa tay hoặc giảm trên 10%. Nhờ quản lý nhập tài khoản của họ.</p>
      <div className="flex flex-col gap-4">
        <TextField label="Tài khoản quản lý" autoComplete="off" autoFocus value={value.userName}
          onChange={(event) => setValue({ ...value, userName: event.target.value })} />
        <TextField label="Mật khẩu" type="password" autoComplete="off" value={value.password}
          onChange={(event) => setValue({ ...value, password: event.target.value })} />
      </div>
      <FormError message={error} />
    </Dialog>
  )
}
