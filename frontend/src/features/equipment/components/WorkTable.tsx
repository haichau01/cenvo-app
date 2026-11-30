import { Money } from '@/components/cenvo/Money'
import { StatusPill } from '@/components/cenvo/StatusPill'
import type { WorkListItem } from '@/lib/api/types'
import { formatShortDateTime } from '@/lib/format'
import { WORK_KIND, WORK_STATUS } from '../lib/labels'

/** Repair and maintenance jobs, newest first. A row opens the job. */
export function WorkTable({ works, onOpen, showAsset = true }: { works: WorkListItem[]; onOpen: (id: string) => void; showAsset?: boolean }) {
  return (
    <table className="stack-table w-full overflow-hidden rounded-(--radius-panel) bg-surface text-table">
      <thead className="border-b border-line text-caption text-ink-muted">
        <tr>
          <th className="px-3 py-2 text-left font-medium">Phiếu</th>
          <th className="px-3 py-2 text-left font-medium">Ngày báo / ghi</th>
          {showAsset && <th className="px-3 py-2 text-left font-medium">Thiết bị</th>}
          <th className="px-3 py-2 text-left font-medium">Nội dung</th>
          <th className="px-3 py-2 text-left font-medium">Người sửa</th>
          <th className="px-3 py-2 text-left font-medium">Trạng thái</th>
          <th className="px-3 py-2 text-right font-medium">Chi phí</th>
        </tr>
      </thead>
      <tbody className="divide-y divide-line">
        {works.map((w) => (
          <tr key={w.id} className="h-11 cursor-pointer hover:bg-concrete" onClick={() => onOpen(w.id)}>
            <td className="px-3">
              <button type="button" className="font-display font-semibold tabular-nums hover:underline"
                onClick={(event) => { event.stopPropagation(); onOpen(w.id) }}>{w.code}</button>
              <span className="ml-2 text-caption text-ink-muted">{WORK_KIND[w.kind]}</span>
            </td>
            <td data-label="Ngày báo" className="px-3 tabular-nums">{formatShortDateTime(w.reportedAt)}</td>
            {showAsset && <td data-label="Thiết bị" className="px-3">{w.assetName} <span className="text-caption text-ink-muted">{w.assetCode}</span></td>}
            <td data-label="Nội dung" className="px-3">{w.title}{w.stopsMachine && w.kind === 'Repair' && <span className="ml-2 text-caption text-stop">Máy ngừng</span>}</td>
            <td data-label="Người sửa" className="px-3">{w.assigneeName}</td>
            <td data-label="Trạng thái" className="px-3"><StatusPill {...WORK_STATUS[w.status]} /></td>
            <td data-label="Chi phí" className="px-3 text-right">{w.status === 'Done' && <Money value={w.totalCost} />}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
