import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import type { ProfitReport as ProfitReportDto } from '@/lib/api/types'
import { useProfitReport } from '../api/reports'
import { MonthPicker } from '../components/MonthPicker'
import { BranchProfitTable, StatementTable } from '../components/ProfitTables'
import { Panel } from '../components/ReportTable'
import { Tile, TileRow } from '../components/StatTiles'
import { marginPercent } from '../lib/metrics'
import { addMonths, monthLabel, monthOf, type MonthRange } from '../lib/months'
import { todayInVietnam } from '../lib/period'
import { ReportState } from './ReportState'

/** Owner only: net profit by month — gross profit of the three businesses minus salaries, equipment and other costs. */
export function ProfitReport() {
  const [thisMonth] = useState(() => monthOf(todayInVietnam()))
  const [months, setMonths] = useState<MonthRange>({ from: addMonths(thisMonth, -2), to: thisMonth })
  const report = useProfitReport(months)

  return (
    <>
      <MonthPicker value={months} thisMonth={thisMonth} onChange={setMonths} />
      <ReportState query={report}>{(data) => <ProfitBody report={data} />}</ReportState>
    </>
  )
}

function ProfitBody({ report }: { report: ProfitReportDto }) {
  const { total } = report
  const margin = marginPercent(total.netProfit, total.sales.revenue)
  const unlocked = report.months.filter((m) => !m.payrollLocked).map((m) => monthLabel(m.month))
  return (
    <>
      <TileRow>
        <Tile label="Lãi ròng" accent="border-ink" note={margin === null ? undefined : `Biên lãi ròng ${margin}%`}>
          <Money value={total.netProfit} className="amount text-amount" />
        </Tile>
        <Tile label="Doanh thu"><Money value={total.sales.revenue} /></Tile>
        <Tile label="Lãi gộp" note="Sau giá vốn, hóa chất, hoa hồng"><Money value={total.sales.grossProfit} /></Tile>
        <Tile label="Chi phí vận hành" note="Lương, thiết bị, hao hụt, chi khác"><Money value={total.expenses} /></Tile>
      </TileRow>
      {unlocked.length > 0 && (
        <p role="note" className="rounded-(--radius-panel) border-l-4 border-lane bg-surface px-5 py-3 text-ink">
          Tháng {unlocked.join(', ')} chưa chốt lương nên lãi ròng chưa trừ lương. Chốt lương ở màn Bảng lương để số liệu đầy đủ.
        </p>
      )}
      <Panel title="Báo cáo lãi lỗ" description="Cà phê, rửa xe tính theo lúc thu tiền; gia dụng theo hóa đơn trừ hàng trả">
        <StatementTable report={report} />
      </Panel>
      {report.branches.length > 1 && (
        <Panel title="So sánh chi nhánh" description="Lương chia theo giờ công từng chi nhánh trong tháng">
          <BranchProfitTable branches={report.branches} />
        </Panel>
      )}
    </>
  )
}
