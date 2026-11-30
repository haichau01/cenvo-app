import { useState, type ReactNode } from 'react'
import { useSearchParams } from 'react-router'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { isOwner } from '@/lib/auth/roles'
import { useSession } from '@/lib/auth/session'
import { PeriodPicker } from '../components/PeriodPicker'
import { todayInVietnam, type Period } from '../lib/period'
import { CafeReport } from '../sections/CafeReport'
import { CombinedReport } from '../sections/CombinedReport'
import { EquipmentInsight } from '../sections/EquipmentInsight'
import { InventoryInsight } from '../sections/InventoryInsight'
import { ProfitReport } from '../sections/ProfitReport'
import { RetailInsight } from '../sections/RetailInsight'
import { StaffInsight } from '../sections/StaffInsight'
import { WashReport } from '../sections/WashReport'

type ReportTab = 'ca-phe' | 'rua-xe' | 'gia-dung' | 'tong' | 'lai-lo' | 'ton-kho' | 'nhan-vien' | 'thiet-bi'

interface TabDef {
  id: ReportTab
  label: string
  description: string
  /** Day-range reports share the period picker above; the others pick their own (months) or show the present. */
  usesPeriod: boolean
  ownerOnly?: boolean
  /** Border class of the selected tab: module colour (Cà phê = robusta, Rửa xe = foam, the rest = ink). */
  color?: string
  Report: (props: { period: Period }) => ReactNode
}

const TABS: TabDef[] = [
  { id: 'ca-phe', label: 'Cà phê', description: 'Tính theo hóa đơn đã thanh toán, giờ Việt Nam.', usesPeriod: true, color: 'border-robusta', Report: CafeReport },
  { id: 'rua-xe', label: 'Rửa xe', description: 'Tính theo phiếu đã thu tiền và gói bán ra, giờ Việt Nam.', usesPeriod: true, color: 'border-foam', Report: WashReport },
  { id: 'gia-dung', label: 'Gia dụng', description: 'Mặt hàng, nhóm khách và tuổi nợ của hàng gia dụng.', usesPeriod: true, Report: RetailInsight },
  { id: 'tong', label: 'Tổng', description: 'Cả quán: cà phê và rửa xe cộng lại.', usesPeriod: true, Report: CombinedReport },
  { id: 'lai-lo', label: 'Lãi lỗ', description: 'Lãi ròng theo tháng: lãi gộp ba mảng trừ lương, thiết bị, hao hụt và chi khác.', usesPeriod: false, ownerOnly: true, Report: ProfitReport },
  { id: 'ton-kho', label: 'Tồn kho', description: 'Tồn kho hiện tại theo giá vốn bình quân.', usesPeriod: false, Report: InventoryInsight },
  { id: 'nhan-vien', label: 'Nhân viên', description: 'Ngày công, giờ làm, đi muộn, xe đã rửa và hoa hồng.', usesPeriod: true, Report: StaffInsight },
  { id: 'thiet-bi', label: 'Thiết bị', description: 'Giờ chạy, sửa chữa, bảo trì và khấu hao theo thiết bị.', usesPeriod: true, Report: EquipmentInsight },
]

/** Reports for managers: one period, many views. The tab lives in the URL so a reload or a shared link keeps it. */
export function ReportsPage() {
  const user = useSession()!.user
  const [today] = useState(() => todayInVietnam())
  const [period, setPeriod] = useState<Period>({ from: today, to: today })
  const [params, setParams] = useSearchParams()
  const tabs = TABS.filter((item) => !item.ownerOnly || isOwner(user))
  const tab = tabs.find((item) => item.id === params.get('phan-he')) ?? tabs[0]

  return (
    <>
      <PageHeader title="Báo cáo" description={tab.description} />
      <div role="tablist" aria-label="Loại báo cáo" className="mb-4 flex gap-1 overflow-x-auto border-b border-line">
        {tabs.map((item) => (
          <button key={item.id} type="button" role="tab" aria-selected={item.id === tab.id}
            onClick={() => setParams({ 'phan-he': item.id }, { replace: true })}
            className={`-mb-px h-11 shrink-0 border-b-2 px-4 font-semibold ${item.id === tab.id ? `${item.color ?? 'border-ink'} text-ink` : 'border-transparent text-ink-muted'}`}>
            {item.label}
          </button>
        ))}
      </div>
      {tab.usesPeriod && <PeriodPicker value={period} today={today} onChange={setPeriod} />}
      <div role="tabpanel" aria-label={tab.label}><tab.Report period={period} /></div>
    </>
  )
}
