import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import type { AssetListItem } from '@/lib/api/types'
import { useSession } from '@/lib/auth/session'
import { useAssets, useDueMaintenance } from '../api/assets'
import { AssetFormDialog } from '../components/AssetFormDialog'
import { DueMaintenanceList } from '../components/DueMaintenanceList'
import { ASSET_STATUS, DUE_STATUS, formatHours } from '../lib/labels'

/** Managers: machines of the branch with run hours, book value, open repairs and due maintenance. */
export function AssetsPage() {
  const user = useSession()!.user
  const navigate = useNavigate()
  const [includeRetired, setIncludeRetired] = useState(false)
  const assets = useAssets(includeRetired)
  const due = useDueMaintenance()
  const [adding, setAdding] = useState(false)
  const canAdd = user.branchId != null

  return (
    <>
      <PageHeader title="Thiết bị" description="Máy móc của chi nhánh: giờ chạy, bảo trì, sửa chữa, khấu hao."
        actions={<>
          <Link to="/thiet-bi/phieu" className="flex h-12 items-center rounded-(--radius-control) border border-line bg-surface px-4 font-medium hover:bg-concrete">
            Phiếu sửa chữa, bảo trì
          </Link>
          {canAdd && <Button onClick={() => setAdding(true)}>Thêm thiết bị</Button>}
        </>} />
      {!canAdd && <p className="mb-4 text-ink-muted">Đang xem toàn chuỗi — chọn một chi nhánh để thêm thiết bị.</p>}
      <DueMaintenanceList items={due.data ?? []} />
      <label className="mb-3 flex items-center gap-2 text-sm">
        <input type="checkbox" checked={includeRetired} onChange={(e) => setIncludeRetired(e.target.checked)} className="size-5" />
        Hiện cả thiết bị đã thanh lý
      </label>
      <FormError message={assets.error?.message ?? due.error?.message} />
      {assets.data?.length === 0 && (
        <EmptyState title="Chưa có thiết bị nào" description="Thêm máy rửa, máy nén khí, máy pha... để theo dõi giờ chạy và bảo trì."
          action={canAdd && <Button variant="secondary" onClick={() => setAdding(true)}>Thêm thiết bị</Button>} />
      )}
      {assets.data && assets.data.length > 0 && <AssetTable assets={assets.data} />}
      {adding && <AssetFormDialog onClose={() => setAdding(false)} onSaved={(id) => navigate(`/thiet-bi/${id}`)} />}
    </>
  )
}

function AssetTable({ assets }: { assets: AssetListItem[] }) {
  return (
    <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
      <thead className="border-b border-line text-caption text-ink-muted">
        <tr>
          <th className="px-3 py-2 text-left font-medium">Thiết bị</th>
          <th className="px-3 py-2 text-left font-medium">Nhóm</th>
          <th className="px-3 py-2 text-left font-medium">Trạng thái</th>
          <th className="px-3 py-2 text-right font-medium">Giờ chạy</th>
          <th className="px-3 py-2 text-left font-medium">Bảo trì</th>
          <th className="px-3 py-2 text-right font-medium">Đang sửa</th>
          <th className="px-3 py-2 text-right font-medium">Khấu hao / tháng</th>
          <th className="px-3 py-2 text-right font-medium">Giá trị còn lại</th>
        </tr>
      </thead>
      <tbody className="divide-y divide-line">
        {assets.map((a) => (
          <tr key={a.id} className={`h-11 ${a.status === 'Retired' ? 'text-ink-muted' : ''}`}>
            <td className="px-3">
              <Link to={`/thiet-bi/${a.id}`} className="font-medium hover:underline">{a.name}</Link>
              <span className="ml-2 text-caption text-ink-muted">{a.code}</span>
            </td>
            <td data-label="Nhóm" className="px-3">{a.category}</td>
            <td data-label="Trạng thái" className="px-3"><StatusPill {...ASSET_STATUS[a.status]} /></td>
            <td data-label="Giờ chạy" className="px-3 text-right tabular-nums">{formatHours(a.runHours)}</td>
            <td data-label="Bảo trì" className="px-3">{a.status !== 'Retired' && <StatusPill {...DUE_STATUS[a.maintenance]} />}</td>
            <td data-label="Đang sửa" className="px-3 text-right tabular-nums">{a.openRepairs || ''}</td>
            <td data-label="Khấu hao / tháng" className="px-3 text-right"><Money value={a.monthlyDepreciation} /></td>
            <td data-label="Giá trị còn lại" className="px-3 text-right"><Money value={a.bookValue} /></td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
