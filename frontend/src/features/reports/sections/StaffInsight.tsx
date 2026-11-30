import { EmptyState } from '@/components/cenvo/EmptyState'
import { Money } from '@/components/cenvo/Money'
import type { StaffReport } from '@/lib/api/types'
import { useStaffReport } from '../api/reports'
import { Panel, ReportTable, th, thNum, tdNum } from '../components/ReportTable'
import type { Period } from '../lib/period'
import { ReportState } from './ReportState'

const hours = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 })

/** Per person in this branch: washes and commission, worked days and hours, late arrivals. */
export function StaffInsight({ period }: { period: Period }) {
  const report = useStaffReport(period)
  return <ReportState query={report}>{(data) => <StaffBody report={data} />}</ReportState>
}

function StaffBody({ report }: { report: StaffReport }) {
  return (
    <Panel title="Hiệu suất nhân viên"
      description="Xe rửa, hoa hồng theo lúc rửa xong; giờ công theo lượt chấm công đã tính (đã duyệt hoặc không cần duyệt)">
      {report.staff.length === 0 ? <EmptyState title="Chưa có ai chấm công hay rửa xe trong kỳ này" /> : (
        <ReportTable head={<>
          <th className={th}>Nhân viên</th><th className={thNum}>Ngày công</th><th className={thNum}>Giờ làm</th>
          <th className={thNum}>Đi muộn</th><th className={thNum}>Xe đã rửa</th><th className={thNum}>Hoa hồng</th>
        </>}>
          {report.staff.map((s) => (
            <tr key={s.employeeId}>
              <td className="px-4">{s.fullName}</td>
              <td className={tdNum}>{s.workDays}</td>
              <td className={tdNum}>{hours.format(s.workedHours)}</td>
              <td className={`${tdNum} ${s.lateCount > 0 ? 'text-stop' : ''}`}>{s.lateCount > 0 ? `${s.lateCount} lần` : '—'}</td>
              <td className={tdNum}>{s.washTickets || '—'}</td>
              <td className={tdNum}><Money value={s.commission} /></td>
            </tr>
          ))}
        </ReportTable>
      )}
    </Panel>
  )
}
