import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import type { RetailReport } from '@/lib/api/types'
import { formatDate, formatQuantity } from '@/lib/format'
import { useRetailReport } from '../api/reports'
import { Panel, ReportTable, th, thNum, tdNum } from '../components/ReportTable'
import { Tile, TileRow } from '../components/StatTiles'
import { marginPercent } from '../lib/metrics'
import type { Period } from '../lib/period'
import { ReportState } from './ReportState'

/** Appliance sales: what sold and earned, which customer groups buy, and how old the money owed is. */
export function RetailInsight({ period }: { period: Period }) {
  const report = useRetailReport(period)
  return <ReportState query={report}>{(data) => <RetailBody report={data} />}</ReportState>
}

function RetailBody({ report }: { report: RetailReport }) {
  const revenue = report.byProduct.reduce((sum, p) => sum + p.revenue, 0)
  const grossProfit = report.byProduct.reduce((sum, p) => sum + p.grossProfit, 0)
  const margin = marginPercent(grossProfit, revenue)
  return (
    <>
      <TileRow>
        <Tile label="Tiền hàng đã bán" accent="border-ink" note="Theo giá bán từng dòng, trước giảm giá cả hóa đơn">
          <Money value={revenue} className="amount text-amount" />
        </Tile>
        <Tile label="Lãi gộp" note={margin === null ? undefined : `Biên lãi gộp ${margin}%`}><Money value={grossProfit} /></Tile>
        <Tile label="Khách đang nợ" note="Tất cả hóa đơn còn nợ"><Money value={report.aging.total} /></Tile>
        <Tile label="Nợ quá 90 ngày"><Money value={report.aging.over90} /></Tile>
      </TileRow>
      <Panel title="Theo mặt hàng" description="Hóa đơn lập trong kỳ; trừ hàng khách trả lại">
        {report.byProduct.length === 0
          ? <EmptyState title="Chưa bán mặt hàng gia dụng nào trong kỳ này" />
          : <ProductTable report={report} />}
      </Panel>
      <div className="grid grid-cols-2 gap-6 max-md:grid-cols-1">
        <Panel title="Theo nhóm khách"><GroupTable report={report} /></Panel>
        <Panel title="Tuổi nợ" description="Tính từ ngày lập hóa đơn"><AgingTable report={report} /></Panel>
      </div>
      <Panel title="Khách nợ nhiều nhất"><DebtorTable report={report} /></Panel>
    </>
  )
}

function ProductTable({ report }: { report: RetailReport }) {
  return (
    <ReportTable head={<>
      <th className={th}>Mặt hàng</th><th className={thNum}>Đã bán</th><th className={thNum}>Trả lại</th>
      <th className={thNum}>Tiền hàng</th><th className={thNum}>Giá vốn</th><th className={thNum}>Lãi gộp</th>
    </>}>
      {report.byProduct.map((p) => (
        <tr key={p.productId}>
          <td className="px-4">{p.productName}</td>
          <td className={tdNum}>{formatQuantity(p.soldQuantity)}</td>
          <td className={tdNum}>{p.returnedQuantity > 0 ? formatQuantity(p.returnedQuantity) : '—'}</td>
          <td className={tdNum}><Money value={p.revenue} /></td>
          <td className={tdNum}><Money value={p.cost} /></td>
          <td className={`${tdNum} font-semibold`}><Money value={p.grossProfit} /></td>
        </tr>
      ))}
    </ReportTable>
  )
}

function GroupTable({ report }: { report: RetailReport }) {
  return (
    <ReportTable head={<><th className={th}>Nhóm</th><th className={thNum}>Hóa đơn</th><th className={thNum}>Doanh thu</th><th className={thNum}>Còn nợ</th></>}>
      {report.byGroup.map((g) => (
        <tr key={g.groupName}>
          <td className="px-4">{g.groupName}</td>
          <td className={tdNum}>{g.invoices}</td>
          <td className={tdNum}><Money value={g.revenue} /></td>
          <td className={tdNum}><Money value={g.due} /></td>
        </tr>
      ))}
    </ReportTable>
  )
}

function AgingTable({ report }: { report: RetailReport }) {
  const rows = [
    { label: 'Đến 30 ngày', value: report.aging.upTo30 },
    { label: '31–60 ngày', value: report.aging.upTo60 },
    { label: '61–90 ngày', value: report.aging.upTo90 },
    { label: 'Trên 90 ngày', value: report.aging.over90 },
  ]
  return (
    <ReportTable head={<><th className={th}>Tuổi nợ</th><th className={thNum}>Số tiền</th></>}>
      {rows.map((r) => <tr key={r.label}><td className="px-4">{r.label}</td><td className={tdNum}><Money value={r.value} /></td></tr>)}
    </ReportTable>
  )
}

function DebtorTable({ report }: { report: RetailReport }) {
  if (report.topDebtors.length === 0) return <EmptyState title="Không có khách nào đang nợ" />
  return (
    <ReportTable head={<><th className={th}>Khách</th><th className={th}>Điện thoại</th><th className={thNum}>Hóa đơn</th><th className={th}>Nợ từ</th><th className={thNum}>Còn nợ</th></>}>
      {report.topDebtors.map((d) => (
        <tr key={d.customerId}>
          <td className="px-4">{d.customerName}</td>
          <td className="px-4 tabular-nums">{d.customerPhone ?? '—'}</td>
          <td className={tdNum}>{d.invoiceCount}</td>
          <td className="px-4 tabular-nums">{formatDate(d.oldestInvoiceAt)}</td>
          <td className={`${tdNum} font-semibold`}><Money value={d.debt} /></td>
        </tr>
      ))}
    </ReportTable>
  )
}
