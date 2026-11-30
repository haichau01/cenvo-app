import { Link } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { Button } from '@/components/ui/Button'
import type { DashboardDto } from '@/lib/api/types'
import { formatDate } from '@/lib/format'
import { useDashboard } from '../api/dashboard'
import { AlertPanels } from './AlertPanels'
import { BranchTodayTable } from './BranchTodayTable'
import { LiveStrip } from './LiveStrip'
import { SegmentTiles } from './SegmentTiles'

/** Managers' home: today vs yesterday, what is open now, and what needs attention (or every branch, for the owner). */
export function TodayDashboard() {
  const dashboard = useDashboard()
  if (dashboard.isPending) return <div aria-busy className="h-64 animate-pulse rounded-(--radius-panel) bg-surface" />
  if (dashboard.isError) {
    return <EmptyState title="Không tải được số liệu hôm nay" description={dashboard.error.message}
      action={<Button variant="secondary" onClick={() => dashboard.refetch()}>Tải lại</Button>} />
  }
  return <DashboardBody data={dashboard.data} />
}

function DashboardBody({ data }: { data: DashboardDto }) {
  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-baseline justify-between gap-4">
        <h2 className="font-display text-block font-semibold">Hôm nay, {formatDate(data.today)}</h2>
        <Link to="/bao-cao" className="text-sm font-semibold underline underline-offset-4">Xem báo cáo</Link>
      </div>
      <SegmentTiles today={data.todayTotal} yesterday={data.yesterdayTotal} />
      <LiveStrip branches={data.branches} />
      {data.branches.length > 1 && <BranchTodayTable branches={data.branches} />}
      {data.alerts && <AlertPanels groups={data.alerts} />}
    </div>
  )
}
