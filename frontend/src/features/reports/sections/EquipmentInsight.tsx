import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { StatusPill, type PillTone } from '@/components/cenvo/StatusPill'
import type { AssetStatus, EquipmentReport } from '@/lib/api/types'
import { useEquipmentReport } from '../api/reports'
import { Panel, ReportTable, th, thNum, tdNum } from '../components/ReportTable'
import { Tile, TileRow } from '../components/StatTiles'
import type { Period } from '../lib/period'
import { ReportState } from './ReportState'

const hours = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 })

const STATUS: Record<AssetStatus, { label: string; tone: PillTone }> = {
  InUse: { label: 'Đang dùng', tone: 'go' },
  Broken: { label: 'Đang hỏng', tone: 'stop' },
  Retired: { label: 'Đã thanh lý', tone: 'muted' },
}

/** Per machine: run hours, finished repairs and maintenance with their cost, depreciation and book value. */
export function EquipmentInsight({ period }: { period: Period }) {
  const report = useEquipmentReport(period)
  return <ReportState query={report}>{(data) => <EquipmentBody report={data} />}</ReportState>
}

function EquipmentBody({ report }: { report: EquipmentReport }) {
  const sum = (pick: (row: EquipmentReport['assets'][number]) => number) => report.assets.reduce((total, row) => total + pick(row), 0)
  return (
    <>
      <TileRow>
        <Tile label="Chi phí thiết bị" accent="border-ink" note="Sửa chữa + bảo trì + khấu hao">
          <Money value={sum((r) => r.totalCost)} className="amount text-amount" />
        </Tile>
        <Tile label="Sửa chữa"><Money value={sum((r) => r.repairCost)} /></Tile>
        <Tile label="Bảo trì"><Money value={sum((r) => r.maintenanceCost)} /></Tile>
        <Tile label="Khấu hao" note="Theo các tháng của kỳ"><Money value={sum((r) => r.depreciation)} /></Tile>
      </TileRow>
      <Panel title="Theo thiết bị" description="Việc đã xong trong kỳ; giờ chạy cộng từ các lượt rửa và số đồng hồ nhập tay">
        {report.assets.length === 0 ? <EmptyState title="Chi nhánh chưa khai báo thiết bị nào" /> : (
          <ReportTable head={<>
            <th className={th}>Thiết bị</th><th className={th}>Trạng thái</th><th className={thNum}>Giờ chạy</th>
            <th className={thNum}>Sửa chữa</th><th className={thNum}>Bảo trì</th><th className={thNum}>Khấu hao</th>
            <th className={thNum}>Tổng chi phí</th><th className={thNum}>Giá trị còn lại</th>
          </>}>
            {report.assets.map((a) => (
              <tr key={a.assetId}>
                <td className="px-4">{a.name} <span className="text-ink-muted">{a.code}</span></td>
                <td className="px-4"><StatusPill {...STATUS[a.status]} /></td>
                <td className={tdNum}>{hours.format(a.runHours)}</td>
                <td className={tdNum}><CountAndCost count={a.repairs} cost={a.repairCost} /></td>
                <td className={tdNum}><CountAndCost count={a.maintenances} cost={a.maintenanceCost} /></td>
                <td className={tdNum}><Money value={a.depreciation} /></td>
                <td className={`${tdNum} font-semibold`}><Money value={a.totalCost} /></td>
                <td className={tdNum}><Money value={a.bookValue} /></td>
              </tr>
            ))}
          </ReportTable>
        )}
      </Panel>
    </>
  )
}

function CountAndCost({ count, cost }: { count: number; cost: number }) {
  if (count === 0) return <span className="text-ink-muted">—</span>
  return <span>{count} lần · <Money value={cost} /></span>
}
