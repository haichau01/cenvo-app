import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { StatusPill } from '@/components/cenvo/StatusPill'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { useAsset } from '../api/assets'
import { useWorks } from '../api/works'
import { AssetFormDialog } from '../components/AssetFormDialog'
import { AssetSummary } from '../components/AssetSummary'
import { PlansSection } from '../components/PlansSection'
import { RetireDialog } from '../components/RetireDialog'
import { RunSection } from '../components/RunSection'
import { UsageSection } from '../components/UsageSection'
import { WorkDialog } from '../components/WorkDialog'
import { WorkTable } from '../components/WorkTable'
import { ASSET_STATUS } from '../lib/labels'

/** One machine: record and depreciation, run hours, wash services that run it, maintenance plans and job history. */
export function AssetPage() {
  const { id = '' } = useParams()
  const asset = useAsset(id)
  const works = useWorks({ assetId: id })
  const [dialog, setDialog] = useState<'edit' | 'retire' | null>(null)
  const [openWork, setOpenWork] = useState<string | null>(null)
  const a = asset.data

  if (asset.isPending) return <p className="text-ink-muted">Đang tải thiết bị...</p>
  if (!a) return <FormError message={asset.error?.message} />
  const active = a.status !== 'Retired'
  return (
    <>
      <Link to="/thiet-bi" className="mb-2 inline-block text-sm font-medium text-ink-muted hover:underline">Thiết bị</Link>
      <PageHeader title={a.name} description={a.code}
        actions={active && <>
          <Button variant="ghost" onClick={() => setDialog('retire')}>Thanh lý</Button>
          <Button variant="secondary" onClick={() => setDialog('edit')}>Sửa thông tin</Button>
        </>} />
      <div className="-mt-4 mb-4"><StatusPill {...ASSET_STATUS[a.status]} /></div>
      <AssetSummary asset={a} />
      <div className="mb-6 grid grid-cols-2 gap-6 max-md:grid-cols-1">
        <PlansSection asset={a} />
        <UsageSection key={a.usages.map((u) => `${u.offeringId}:${u.minutes}`).join()} asset={a} />
        <div className="col-span-2"><RunSection asset={a} /></div>
      </div>
      <h2 className="mb-3 font-display text-block font-semibold">Lịch sử sửa chữa, bảo trì</h2>
      <FormError message={works.error?.message} />
      {works.data?.length === 0 && <p className="text-ink-muted">Chưa có phiếu nào cho thiết bị này.</p>}
      {works.data && works.data.length > 0 && <WorkTable works={works.data} onOpen={setOpenWork} showAsset={false} />}
      {dialog === 'edit' && <AssetFormDialog asset={a} onClose={() => setDialog(null)} />}
      {dialog === 'retire' && <RetireDialog asset={a} onClose={() => setDialog(null)} />}
      {openWork && <WorkDialog id={openWork} onClose={() => setOpenWork(null)} />}
    </>
  )
}
