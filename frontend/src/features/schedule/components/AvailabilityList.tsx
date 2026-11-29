import { useState } from 'react'
import { Button } from '@/components/ui/Button'
import { Dialog } from '@/components/ui/Dialog'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import type { Availability } from '@/lib/api/types'
import { useClearAvailability, useSetAvailability } from '../api/requests'
import { AVAILABILITY_DAYS, availabilityText } from '../lib/requests'
import { addDays, dayLabel, timeLabel } from '../lib/week'
import { Section } from './MyRequestLists'

/** The next two weeks, one row a day: tap to say when I am free (the manager sees it while planning). */
export function AvailabilityList({ today, entries }: { today: string; entries: Availability[] }) {
  const [editing, setEditing] = useState<string | null>(null)
  const days = Array.from({ length: AVAILABILITY_DAYS }, (_, i) => addDays(today, i + 1))
  return (
    <Section title="Lịch rảnh">
      <p className="text-caption text-ink-muted">Báo ngày bạn có thể đi làm thêm để quản lý xếp ca.</p>
      <ul className="divide-y divide-line rounded-(--radius-panel) bg-surface">
        {days.map((day) => {
          const entry = entries.find((e) => e.date === day)
          return (
            <li key={day}>
              <button type="button" onClick={() => setEditing(day)} className="flex min-h-12 w-full items-center justify-between px-4 text-left
                focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-foam">
                <span className="tabular-nums">{dayLabel(day).weekday} {dayLabel(day).date}</span>
                <span className={entry ? 'font-medium text-go' : 'text-ink-muted'}>{availabilityText(entry)}</span>
              </button>
            </li>
          )
        })}
      </ul>
      {editing && <AvailabilityDialog day={editing} entry={entries.find((e) => e.date === editing)} onClose={() => setEditing(null)} />}
    </Section>
  )
}

function AvailabilityDialog({ day, entry, onClose }: { day: string; entry: Availability | undefined; onClose: () => void }) {
  const save = useSetAvailability()
  const clear = useClearAvailability()
  const [from, setFrom] = useState(entry?.fromTime ? timeLabel(entry.fromTime) : '')
  const [to, setTo] = useState(entry?.toTime ? timeLabel(entry.toTime) : '')

  function handleSave() {
    save.mutate({ date: day, fromTime: from || null, toTime: to || null, note: null }, { onSuccess: onClose })
  }

  return (
    <Dialog open onClose={onClose} title={`Rảnh ${dayLabel(day).weekday} ${dayLabel(day).date}`}>
      <div className="flex flex-col gap-4">
        <p className="text-ink-muted">Để trống giờ nếu rảnh cả ngày.</p>
        <div className="grid grid-cols-2 gap-3">
          <TextField label="Từ" type="time" value={from} onChange={(e) => setFrom(e.target.value)} />
          <TextField label="Đến" type="time" value={to} onChange={(e) => setTo(e.target.value)} />
        </div>
        <FormError message={save.error?.message ?? clear.error?.message} />
        <div className="flex flex-wrap justify-end gap-3">
          {entry && <Button variant="secondary" busy={clear.isPending} onClick={() => clear.mutate(day, { onSuccess: onClose })}>Không rảnh</Button>}
          <Button busy={save.isPending} onClick={handleSave}>Lưu</Button>
        </div>
      </div>
    </Dialog>
  )
}
