import { describe, expect, it } from 'vitest'
import { changeText, compareToYesterday } from './compare'

describe('compareToYesterday', () => {
  it('rounds the change to whole percent', () => {
    expect(compareToYesterday(1_150_000, 1_000_000)).toEqual({ trend: 'up', percent: 15 })
    expect(compareToYesterday(800_000, 1_000_000)).toEqual({ trend: 'down', percent: 20 })
    expect(compareToYesterday(1_001_000, 1_000_000)).toEqual({ trend: 'same', percent: 0 })
  })

  it('does not invent a percent when yesterday had nothing', () => {
    expect(compareToYesterday(500_000, 0)).toEqual({ trend: 'new', percent: null })
    expect(compareToYesterday(0, 0).trend).toBe('same')
    expect(changeText(compareToYesterday(0, 200_000))).toBe('Giảm 100% so với hôm qua')
  })
})
