import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import { SelectField } from '@/components/ui/SelectField'
import type { InventoryReport } from '@/lib/api/types'
import { formatDate, formatQuantity } from '@/lib/format'
import { useInventoryReport } from '../api/reports'
import { Panel, ReportTable, ShareBar, th, thNum, tdNum } from '../components/ReportTable'
import { Tile, TileRow } from '../components/StatTiles'
import { share } from '../lib/metrics'
import { ReportState } from './ReportState'

const SLOW_DAY_OPTIONS = [30, 60, 90, 180]

/** Stock as it stands now: value by warehouse and category, items below minimum, stock that is not moving. */
export function InventoryInsight() {
  const [slowDays, setSlowDays] = useState(60)
  const report = useInventoryReport(slowDays)
  return (
    <>
      <div className="mb-6 w-64">
        <SelectField label="Hàng chậm luân chuyển: không xuất trong" value={String(slowDays)}
          onChange={(value) => setSlowDays(Number(value))}
          options={SLOW_DAY_OPTIONS.map((days) => ({ value: String(days), label: `${days} ngày` }))} />
      </div>
      <ReportState query={report}>{(data) => <InventoryBody report={data} />}</ReportState>
    </>
  )
}

function InventoryBody({ report }: { report: InventoryReport }) {
  const slowValue = report.slowMoving.reduce((sum, item) => sum + item.value, 0)
  return (
    <>
      <TileRow>
        <Tile label="Giá trị tồn kho" accent="border-ink" note="Theo giá vốn bình quân hiện tại">
          <Money value={report.totalValue} className="amount text-amount" />
        </Tile>
        <Tile label="Dưới mức tối thiểu" note="Mặt hàng × kho"><span className="tabular-nums">{report.belowMinimum}</span></Tile>
        <Tile label="Hàng chậm luân chuyển" note={`Không xuất trong ${report.slowDays} ngày`}>
          <span className="tabular-nums">{report.slowMoving.length}</span>
        </Tile>
        <Tile label="Vốn nằm ở hàng chậm"><Money value={slowValue} /></Tile>
      </TileRow>
      <div className="grid grid-cols-2 gap-6 max-md:grid-cols-1">
        <Panel title="Theo kho"><ValueTable rows={report.byWarehouse} total={report.totalValue} label="Kho" /></Panel>
        <Panel title="Theo nhóm hàng"><ValueTable rows={report.byCategory} total={report.totalValue} label="Nhóm" /></Panel>
      </div>
      <Panel title="Hàng chậm luân chuyển" description="Còn tồn nhưng không xuất (bán, dùng, chuyển) trong khoảng đã chọn — tối đa 50 dòng">
        {report.slowMoving.length === 0 ? <EmptyState title="Mọi mặt hàng còn tồn đều đang luân chuyển" /> : (
          <ReportTable head={<>
            <th className={th}>Mặt hàng</th><th className={th}>Kho</th><th className={thNum}>Tồn</th>
            <th className={thNum}>Giá trị</th><th className={th}>Xuất gần nhất</th>
          </>}>
            {report.slowMoving.map((item) => (
              <tr key={`${item.warehouseName}-${item.productCode}`}>
                <td className="px-4">{item.productName} <span className="text-ink-muted">{item.productCode}</span></td>
                <td className="px-4">{item.warehouseName}</td>
                <td className={tdNum}>{formatQuantity(item.quantity)} {item.unitName}</td>
                <td className={tdNum}><Money value={item.value} /></td>
                <td className="px-4 tabular-nums">{item.lastOutAt ? formatDate(item.lastOutAt) : 'Chưa xuất lần nào'}</td>
              </tr>
            ))}
          </ReportTable>
        )}
      </Panel>
    </>
  )
}

function ValueTable({ rows, total, label }: { rows: InventoryReport['byWarehouse']; total: number; label: string }) {
  if (rows.length === 0) return <EmptyState title="Kho đang trống" />
  return (
    <ReportTable head={<><th className={th}>{label}</th><th className={thNum}>Mặt hàng</th><th className={thNum}>Giá trị</th><th className={thNum}>Tỷ trọng</th></>}>
      {rows.map((row) => (
        <tr key={row.name}>
          <td className="px-4">{row.name}</td>
          <td className={tdNum}>{row.products}</td>
          <td className={tdNum}><Money value={row.value} /></td>
          <td className={tdNum}><ShareBar value={share(row.value, total)} /></td>
        </tr>
      ))}
    </ReportTable>
  )
}
