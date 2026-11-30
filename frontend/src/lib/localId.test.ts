import { afterEach, describe, expect, it, vi } from 'vitest'
import { localId } from './localId'

describe('localId', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('uses randomUUID when the page is a secure context', () => {
    expect(localId()).toMatch(/^[0-9a-f-]{36}$/)
  })

  it('still works over plain http on the LAN, where randomUUID is missing', () => {
    const insecure = { getRandomValues: crypto.getRandomValues.bind(crypto) }
    vi.stubGlobal('crypto', insecure)
    const first = localId()
    expect(first).toMatch(/^[0-9a-f]{32}$/)
    expect(localId()).not.toBe(first)
  })
})
