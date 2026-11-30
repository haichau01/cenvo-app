import { describe, expect, it } from 'vitest'
import type { UserIdentity } from '@/lib/api/types'
import { homeSections } from './homeLinks'

const userWith = (...roles: string[]) => ({ roles }) as unknown as UserIdentity
const labels = (roles: string[]) =>
  homeSections(userWith(...roles)).map((section) => [section.id, section.links.map((link) => link.to)])

describe('homeSections', () => {
  it('puts management before personal links for managers', () => {
    expect(homeSections(userWith('BranchManager')).map((s) => s.id)).toEqual(['work', 'manage', 'mine'])
  })

  it('gives a washer the wash screens and no management section', () => {
    expect(labels(['Washer'])).toEqual([
      ['work', ['/pos', '/pha-che', '/rua-xe', '/rua-xe/tiep-nhan']],
      ['mine', ['/lich-cua-toi', '/cham-cong', '/luong-cua-toi', '/bao-hong']],
    ])
  })

  it('shows a cashier the punch kiosk under management, not the owner screens', () => {
    const manage = homeSections(userWith('Cashier')).find((s) => s.id === 'manage')!
    expect(manage.links.map((l) => l.to)).toEqual(['/may-cham-cong'])
  })

  it('shows owner-only screens to an admin', () => {
    const manage = homeSections(userWith('Admin')).find((s) => s.id === 'manage')!
    expect(manage.links.map((l) => l.to)).toEqual(expect.arrayContaining(['/nhan-su', '/luong', '/thiet-lap']))
  })
})
