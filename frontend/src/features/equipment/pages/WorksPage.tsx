import { useState } from 'react'
import { Link } from 'react-router'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { FormError } from '@/components/ui/FormError'
import { SelectField } from '@/components/ui/SelectField'
import type { WorkKind, WorkStatus } from '@/lib/api/types'
import { useWorks } from '../api/works'
import { WorkDialog } from '../components/WorkDialog'
import { WorkTable } from '../components/WorkTable'
import { WORK_KIND, WORK_STATUS } from '../lib/labels'

const STATUS_OPTIONS = (Object.keys(WORK_STATUS) as WorkStatus[]).map((value) => ({ value, label: WORK_STATUS[value].label }))
const KIND_OPTIONS = (Object.keys(WORK_KIND) as WorkKind[]).map((value) => ({ value, label: WORK_KIND[value] }))

/** Managers: every repair and maintenance job of the branch; open a job to assign, complete or cancel it. */
export function WorksPage() {
  const [status, setStatus] = useState('')
  const [kind, setKind] = useState('')
  const works = useWorks({ status: (status || undefined) as WorkStatus | undefined, kind: (kind || undefined) as WorkKind | undefined })
  const [openId, setOpenId] = useState<string | null>(null)

  return (
    <>
      <PageHeader title="Sửa chữa, bảo trì" description="Nhân viên báo hỏng ở màn Báo hỏng; quản lý giao sửa và ghi chi phí ở đây."
        actions={<Link to="/thiet-bi" className="flex h-12 items-center rounded-(--radius-control) border border-line bg-surface px-4 font-medium hover:bg-concrete">
          Danh sách thiết bị
        </Link>} />
      <div className="mb-4 flex gap-4 max-sm:grid max-sm:grid-cols-2 max-sm:gap-3">
        <SelectField label="Trạng thái" value={status} onChange={setStatus} options={STATUS_OPTIONS} placeholder="Tất cả" className="w-48 max-sm:w-full" />
        <SelectField label="Loại" value={kind} onChange={setKind} options={KIND_OPTIONS} placeholder="Tất cả" className="w-48 max-sm:w-full" />
      </div>
      <FormError message={works.error?.message} />
      {works.data?.length === 0 && (
        <EmptyState title="Không có phiếu nào" description="Máy hỏng thì báo ở màn Báo hỏng; bảo trì định kỳ ghi trong trang từng thiết bị."
          action={<Link to="/bao-hong" className="font-medium underline">Báo hỏng</Link>} />
      )}
      {works.data && works.data.length > 0 && <WorkTable works={works.data} onOpen={setOpenId} />}
      {openId && <WorkDialog id={openId} onClose={() => setOpenId(null)} />}
    </>
  )
}
