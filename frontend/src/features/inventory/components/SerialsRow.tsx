import { useState } from 'react'
import { parseSerials, type DraftLine } from '../lib/documentForm'

/**
 * Serial entry under a serial-tracked line: one code per line (scanners end each code with Enter).
 * The count next to it must match the quantity; the server refuses the document otherwise.
 */
export function SerialsRow({ line, colSpan, onChange }: { line: DraftLine; colSpan: number; onChange: (serials: string[]) => void }) {
  const [text, setText] = useState(line.serials.join('\n'))
  const matches = line.serials.length === line.quantity
  return (
    <tr className="border-b border-line bg-concrete/60">
      <td colSpan={colSpan} className="px-3 py-2">
        <label className="flex items-start gap-3">
          <span className="w-28 shrink-0 pt-2 text-caption font-medium text-ink-muted">Serial (mỗi dòng 1 máy)</span>
          <textarea rows={Math.min(Math.max(line.quantity, 2), 6)} value={text} spellCheck={false}
            aria-label={`Serial của ${line.productName}`}
            onChange={(event) => { setText(event.target.value); onChange(parseSerials(event.target.value)) }}
            className="min-w-0 flex-1 rounded-(--radius-control) border border-line bg-surface px-3 py-2 font-medium tabular-nums
              focus:outline-2 focus:outline-offset-2 focus:outline-foam" />
          <span className={`w-28 shrink-0 pt-2 text-caption font-medium tabular-nums ${matches ? 'text-go' : 'text-stop'}`}>
            {line.serials.length}/{line.quantity} serial
          </span>
        </label>
      </td>
    </tr>
  )
}
