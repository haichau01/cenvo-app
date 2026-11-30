import { useState } from 'react'
import { Money } from '@/components/cenvo/Money'
import { Button } from '@/components/ui/Button'
import { TextField } from '@/components/ui/TextField'
import type { RetailCustomer } from '@/lib/api/types'
import { useDebounced } from '@/lib/useDebounced'
import { useCustomers } from '../api/sales'
import { CustomerFormDialog } from './CustomerFormDialog'

interface CustomerPickerProps {
  customer: RetailCustomer | undefined
  onChange: (id: string | null) => void
  canSetCredit: boolean
}

/** Walk-in by default; pick a customer to use their group prices or to sell on credit. */
export function CustomerPicker({ customer, onChange, canSetCredit }: CustomerPickerProps) {
  const [query, setQuery] = useState('')
  const [adding, setAdding] = useState(false)
  const search = useDebounced(query.trim())
  const results = useCustomers(search)
  const showResults = search.length >= 2 && !customer

  if (customer) return <SelectedCustomer customer={customer} onClear={() => onChange(null)} />
  return (
    <div className="relative">
      <div className="flex items-end gap-2">
        <TextField label="Khách hàng" placeholder="Khách lẻ — gõ tên hoặc SĐT" className="flex-1" value={query}
          onChange={(event) => setQuery(event.target.value)} />
        <Button variant="secondary" onClick={() => setAdding(true)}>Thêm khách</Button>
      </div>
      {showResults && (
        <ul className="absolute inset-x-0 top-full z-10 mt-1 max-h-64 overflow-y-auto rounded-(--radius-panel) border border-line bg-surface shadow-overlay">
          {results.data?.length === 0 && <li className="px-3 py-3 text-ink-muted">Không có khách này. Bấm “Thêm khách”.</li>}
          {results.data?.map((c) => (
            <li key={c.id}>
              <button type="button" className="flex h-12 w-full items-center justify-between gap-3 px-3 text-left hover:bg-concrete"
                onClick={() => { onChange(c.id); setQuery('') }}>
                <span><span className="font-medium">{c.name}</span> <span className="text-ink-muted tabular-nums">{c.phone}</span></span>
                <span className="text-caption text-ink-muted">{c.groupName}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
      {adding && (
        <CustomerFormDialog canSetCredit={canSetCredit} onClose={() => setAdding(false)}
          onSaved={(id) => { setAdding(false); onChange(id) }} />
      )}
    </div>
  )
}

function SelectedCustomer({ customer, onClear }: { customer: RetailCustomer; onClear: () => void }) {
  return (
    <div className="flex items-start justify-between gap-3 rounded-(--radius-panel) border border-line px-3 py-2">
      <div className="text-sm">
        <p className="font-semibold">{customer.name} <span className="font-normal tabular-nums text-ink-muted">{customer.phone}</span></p>
        <p className="text-ink-muted">
          {customer.groupName ?? 'Giá bán lẻ'} · Đang nợ <Money value={customer.debt} /> · Hạn mức <Money value={customer.creditLimit} />
        </p>
      </div>
      <Button variant="ghost" onClick={onClear} aria-label="Bỏ chọn khách">Đổi</Button>
    </div>
  )
}
