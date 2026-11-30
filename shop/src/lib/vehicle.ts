import type { VehicleType } from './api/types'

/** Same labels and order as the staff app (frontend/src/lib/vehicle.ts). Cars only. */
export const VEHICLE_TYPES: { value: VehicleType; label: string }[] = [
  { value: 'Sedan', label: '4–5 chỗ' },
  { value: 'SevenSeater', label: '7 chỗ' },
  { value: 'Pickup', label: 'Bán tải' },
  { value: 'Suv', label: 'SUV' },
]

export function vehicleLabel(type: VehicleType): string {
  return VEHICLE_TYPES.find((option) => option.value === type)?.label ?? type
}
