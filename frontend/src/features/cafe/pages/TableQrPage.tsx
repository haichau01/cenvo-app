import { useNavigate } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { QrCode } from '@/components/cenvo/QrCode'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { toast } from '@/components/ui/toastStore'
import type { TableQr } from '@/lib/api/types'
import { useBrand } from '@/lib/appSettings'
import { useRotateTableQr, useTableQrCodes } from '../api/tableQr'
import { tableOrderUrl } from '../lib/tableQr'

/**
 * /in/ma-qr-ban — one card per table to print and stand on it. Guests scan to order; the cashier approves each order.
 * The QR changes by itself once the table's guests have paid, so the card shows the current one: reprint after rotating.
 */
export function TableQrPage() {
  const navigate = useNavigate()
  const tables = useTableQrCodes()

  return (
    <div className="min-h-dvh bg-concrete px-6 py-6 print:bg-white print:p-0">
      <header className="mx-auto mb-6 flex max-w-5xl flex-wrap items-center gap-3 print:hidden">
        <Button variant="ghost" onClick={() => navigate(-1)}>Quay lại</Button>
        <div className="mr-auto">
          <h1 className="font-display text-screen font-semibold">Mã QR gọi món tại bàn</h1>
          <p className="text-ink-muted">Khách quét mã để gọi món, thu ngân duyệt rồi mới gửi pha chế. Khách thanh toán xong, mã của bàn tự đổi.</p>
        </div>
        <Button onClick={() => window.print()} disabled={!tables.data?.length}>In tất cả</Button>
      </header>
      {tables.isPending && <p className="mx-auto max-w-5xl text-ink-muted">Đang tải danh sách bàn…</p>}
      <FormError message={tables.error?.message} />
      {tables.data?.length === 0 && <EmptyState title="Chưa có bàn nào" description="Thêm khu vực và bàn trước khi in mã QR." />}
      <ul className="mx-auto grid max-w-5xl gap-4 sm:grid-cols-2 lg:grid-cols-3 print:grid-cols-3 print:gap-0">
        {tables.data?.map((table) => <TableCard key={table.id} table={table} />)}
      </ul>
    </div>
  )
}

function TableCard({ table }: { table: TableQr }) {
  const brand = useBrand()
  const rotate = useRotateTableQr()

  function handleRotate() {
    if (!window.confirm(`Đổi mã QR của ${table.name}? Mã đang dán trên bàn sẽ không dùng được nữa, cần in lại.`)) return
    rotate.mutate(table.id, { onSuccess: () => toast.success(`Đã đổi mã QR ${table.name}. In lại thẻ của bàn.`) })
  }

  return (
    <li className="flex break-inside-avoid flex-col items-center gap-3 rounded-(--radius-panel) border-t-4 border-robusta bg-surface p-5 text-center print:rounded-none print:border print:border-line">
      <p className="text-caption text-ink-muted">{brand.name}{table.areaName && ` · ${table.areaName}`}</p>
      <p className="font-display text-[2rem] leading-none font-bold">{table.name}</p>
      <QrCode value={tableOrderUrl(table.branchId, table.qrToken)} label={`Mã QR gọi món ${table.name}`} className="w-48" />
      <p>Quét mã để xem menu và gọi món.<br />Nhân viên xác nhận rồi mới pha.</p>
      <Button variant="secondary" busy={rotate.isPending} onClick={handleRotate} className="print:hidden">Đổi mã</Button>
      <FormError message={rotate.error?.message} />
    </li>
  )
}
