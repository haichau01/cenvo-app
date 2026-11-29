import { describe, expect, it } from 'vitest'
import { dueText, formatHours, intervalText } from './labels'

describe('equipment labels', () => {
  it('formats run hours with Vietnamese separators', () => {
    expect(formatHours(1250.5)).toBe('1.250,5 giờ')
    expect(formatHours(100)).toBe('100 giờ')
  })

  it('describes whichever interval applies', () => {
    expect(dueText(5, null)).toBe('Còn 5 ngày')
    expect(dueText(-2, 30)).toBe('Quá 2 ngày hoặc còn 30 giờ')
    expect(dueText(null, -1.5)).toBe('Quá 1,5 giờ')
    expect(dueText(0, null)).toBe('Hôm nay')
  })

  it('names the plan interval', () => {
    expect(intervalText(30, null)).toBe('Mỗi 30 ngày')
    expect(intervalText(null, 500)).toBe('Mỗi 500 giờ chạy')
    expect(intervalText(90, 500)).toBe('Mỗi 90 ngày hoặc 500 giờ chạy')
  })
})
