import { useState } from 'react'
import { EmptyState } from '@/components/cenvo/EmptyState'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import type { CustomerGroup } from '@/lib/api/types'
import { useDeleteGroup, useSaveGroup } from '../api/money'
import { useGroups } from '../api/sales'
import { GroupPriceTable } from '../components/GroupPriceTable'

/** Managers: customer groups (khách sỉ, đại lý…) and each group's fixed prices. Shared by every branch. */
export function GroupsPage() {
  const groups = useGroups()
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [editing, setEditing] = useState<CustomerGroup | 'new' | null>(null)
  const remove = useDeleteGroup()
  const selected = groups.data?.find((g) => g.id === selectedId) ?? groups.data?.[0]

  return (
    <>
      <PageHeader title="Bảng giá theo nhóm khách" description="Giá cố định cho từng nhóm; hàng chưa đặt giá thì bán theo giá chi nhánh."
        actions={<Button onClick={() => setEditing('new')}>Thêm nhóm</Button>} />
      <FormError message={groups.error?.message ?? remove.error?.message} />
      {groups.data?.length === 0 && <EmptyState title="Chưa có nhóm khách" action={<Button onClick={() => setEditing('new')}>Thêm nhóm</Button>} />}
      {selected && (
        <div className="grid grid-cols-[16rem_1fr] gap-6 max-md:grid-cols-1">
          <ul className="flex flex-col gap-1">
            {groups.data!.map((g) => (
              <li key={g.id}>
                <button type="button" onClick={() => setSelectedId(g.id)}
                  className={`flex min-h-12 w-full flex-col justify-center rounded-(--radius-control) px-3 py-1 text-left
                    ${g.id === selected.id ? 'bg-ink text-white' : 'hover:bg-surface'}`}>
                  <span className="font-medium">{g.name}</span>
                  <span className="text-caption opacity-75">{g.priceCount} giá · {g.customerCount} khách</span>
                </button>
              </li>
            ))}
          </ul>
          <div>
            <div className="mb-3 flex flex-wrap items-center gap-3">
              <h2 className="font-display text-block font-semibold">{selected.name}</h2>
              {selected.note && <span className="text-ink-muted">{selected.note}</span>}
              <Button variant="ghost" onClick={() => setEditing(selected)}>Sửa tên</Button>
              {selected.customerCount === 0 && <Button variant="ghost" busy={remove.isPending} onClick={() => remove.mutate(selected.id)}>Xóa nhóm</Button>}
            </div>
            <GroupPriceTable key={selected.id} groupId={selected.id} />
          </div>
        </div>
      )}
      {editing && <GroupDialog group={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} onSaved={setSelectedId} />}
    </>
  )
}

function GroupDialog({ group, onClose, onSaved }: { group?: CustomerGroup; onClose: () => void; onSaved: (id: string) => void }) {
  const save = useSaveGroup()
  const [name, setName] = useState(group?.name ?? '')
  const [note, setNote] = useState(group?.note ?? '')
  return (
    <Dialog open onClose={onClose} title={group ? 'Sửa nhóm khách' : 'Thêm nhóm khách'}
      footer={<>
        <Button variant="secondary" onClick={onClose}>Đóng</Button>
        <Button busy={save.isPending} disabled={!name.trim()} onClick={() => save.mutate({ id: group?.id, input: { name, note: note || null } },
          { onSuccess: (id) => { onSaved(id); onClose() } })}>Lưu nhóm</Button>
      </>}>
      <div className="flex flex-col gap-4">
        <TextField label="Tên nhóm" value={name} autoFocus maxLength={100} onChange={(e) => setName(e.target.value)} />
        <TextField label="Ghi chú" value={note} maxLength={500} onChange={(e) => setNote(e.target.value)} />
      </div>
      <FormError message={save.error?.message} />
    </Dialog>
  )
}
