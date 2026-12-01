import { describe, expect, it } from 'vitest'
import type { OnlineOrder } from '@/lib/api/types'
import { sortInbox } from './inbox'

const order = (code: string, extra: Partial<OnlineOrder>): OnlineOrder =>
  ({ id: code, code, status: 'Confirmed', refundDue: false, refundedAt: null, ...extra }) as OnlineOrder

describe('sortInbox', () => {
  it('puts orders to act on first, oldest on top', () => {
    const { toAct } = sortInbox([
      order('DH3', { status: 'Pending' }),
      order('DH2', { status: 'Confirmed' }),
      order('DH1', { status: 'AwaitingTransfer' }),
    ])
    expect(toAct.map((o) => o.code)).toEqual(['DH1', 'DH3'])
  })

  it('keeps unpaid refunds apart until marked refunded', () => {
    const { refunds, rest } = sortInbox([
      order('DH5', { status: 'Rejected', refundDue: true }),
      order('DH4', { status: 'Rejected', refundDue: true, refundedAt: '2026-11-30T03:00:00Z' }),
    ])
    expect(refunds.map((o) => o.code)).toEqual(['DH5'])
    expect(rest.map((o) => o.code)).toEqual(['DH4'])
  })
})
