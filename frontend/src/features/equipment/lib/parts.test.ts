import { describe, expect, it } from 'vitest'
import { toPartInputs } from './parts'

describe('toPartInputs', () => {
  it('keeps only rows with a product and a positive quantity', () => {
    expect(toPartInputs([
      { productId: 'a', unitId: null, quantity: 2 },
      { productId: '', unitId: null, quantity: 1 },
      { productId: 'b', unitId: 'u', quantity: 0 },
    ])).toEqual([{ productId: 'a', unitId: null, quantity: 2 }])
  })
})
