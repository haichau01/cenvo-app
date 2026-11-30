import { Car, Coffee, CookingPot, ReceiptText, type LucideIcon } from 'lucide-react'

export type ModuleTone = 'cafe' | 'wash' | 'core'

export interface Section {
  path: string
  label: string
  module: ModuleTone
  icon: LucideIcon
  /** Shown on the home page tile; the "my orders" tab has none. */
  pitch?: string
}

/** The shop's bottom tabs (storefront.md): café, car wash, appliances, my orders. */
export const sections: readonly Section[] = [
  { path: '/ca-phe', label: 'Cà phê', module: 'cafe', icon: Coffee, pitch: 'Xem menu, đặt trước lấy tại quán hoặc giao tận nơi' },
  { path: '/rua-xe', label: 'Rửa xe', module: 'wash', icon: Car, pitch: 'Bảng giá theo loại xe, đặt lịch rửa không phải chờ' },
  { path: '/gia-dung', label: 'Gia dụng', module: 'core', icon: CookingPot, pitch: 'Đồ gia dụng chính hãng, giao nội thành hoặc nhận tại cửa hàng' },
  { path: '/don', label: 'Đơn của tôi', module: 'core', icon: ReceiptText },
]
