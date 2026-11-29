import { describe, expect, it } from 'vitest'
import { availabilityText, isSwapOpen, leaveDuration, requestStatus, swapStatus } from './requests'

describe('requests', () => {
  it('shows leave in days of 8 hours', () => {
    expect(leaveDuration(12 * 480)).toBe('12 ngày')
    expect(leaveDuration(480 + 240)).toBe('1 ngày 4 giờ')
    expect(leaveDuration(90)).toBe('1,5 giờ')
    expect(leaveDuration(0)).toBe('0 giờ')
  })

  it('labels waiting statuses quietly (staff have nothing to do)', () => {
    expect(requestStatus('Pending').tone).toBe('muted')
    expect(swapStatus('AwaitingPeer').label).toBe('Chờ đồng nghiệp')
    expect(isSwapOpen('AwaitingManager')).toBe(true)
    expect(isSwapOpen('Declined')).toBe(false)
  })

  it('describes availability', () => {
    expect(availabilityText(undefined)).toBe('Chưa báo')
    expect(availabilityText({ fromTime: null, toTime: null })).toBe('Rảnh cả ngày')
    expect(availabilityText({ fromTime: '08:00:00', toTime: '12:00:00' })).toBe('Rảnh 08:00–12:00')
  })
})
