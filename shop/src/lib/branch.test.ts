import { describe, expect, it } from 'vitest'
import { resolveBranchId } from './branch'

describe('resolveBranchId', () => {
  it('keeps the branch the customer chose', () => {
    expect(resolveBranchId(['a', 'b'], 'b')).toBe('b')
  })

  it('falls back to the first branch when the saved one closed', () => {
    expect(resolveBranchId(['a', 'b'], 'gone')).toBe('a')
  })

  it('falls back to the first branch when nothing was saved', () => {
    expect(resolveBranchId(['a', 'b'], null)).toBe('a')
  })

  it('has no branch when the chain has none open', () => {
    expect(resolveBranchId([], 'a')).toBeNull()
  })
})
