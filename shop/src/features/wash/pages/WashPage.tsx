import { useState } from 'react'
import { Clock } from 'lucide-react'
import { Money } from '@/components/Money'
import { QueryState } from '@/components/QueryState'
import type { ShopWashPackage, ShopWashService, VehicleType } from '@/lib/api/types'
import { VEHICLE_TYPES, vehicleLabel } from '@/lib/vehicle'
import { useWashPriceList } from '../api'

/** Car wash price list: the customer picks their vehicle type and sees what each service costs for it. */
export function WashPage() {
  const [vehicle, setVehicle] = useState<VehicleType>('Sedan')
  const prices = useWashPriceList()
  const services = prices.data?.services ?? []
  const packages = (prices.data?.packages ?? []).filter((p) => p.vehicleType == null || p.vehicleType === vehicle)

  return (
    <div className="flex flex-col gap-6 pt-2">
      <h1 className="font-display text-screen font-semibold">Bảng giá rửa xe</h1>
      <VehiclePicker value={vehicle} onChange={setVehicle} />
      <QueryState query={prices} isEmpty={services.length === 0} emptyText="Chưa có dịch vụ rửa xe nào.">
        <ul className="flex flex-col gap-2">
          {services.map((s) => <ServiceRow key={s.id} service={s} vehicle={vehicle} />)}
        </ul>
        {packages.length > 0 && <PackageList packages={packages} />}
        <p className="text-caption text-ink-muted">Giá áp dụng cho mọi chi nhánh. Đặt lịch rửa online sắp có.</p>
      </QueryState>
    </div>
  )
}

function VehiclePicker({ value, onChange }: { value: VehicleType; onChange: (type: VehicleType) => void }) {
  return (
    <fieldset>
      <legend className="mb-2 font-medium">Xe của bạn</legend>
      <div className="grid grid-cols-4 gap-1 rounded-[10px] bg-surface p-1">
        {VEHICLE_TYPES.map((type) => (
          <label key={type.value}
            className="flex min-h-12 cursor-pointer items-center justify-center rounded-[6px] text-center font-medium text-ink-muted
              has-checked:bg-(--module) has-checked:text-white has-focus-visible:outline-2 has-focus-visible:outline-foam">
            <input type="radio" name="vehicle" value={type.value} checked={value === type.value}
              onChange={() => onChange(type.value)} className="sr-only" />
            {type.label}
          </label>
        ))}
      </div>
    </fieldset>
  )
}

function ServiceRow({ service, vehicle }: { service: ShopWashService; vehicle: VehicleType }) {
  const price = service.prices.find((p) => p.vehicleType === vehicle)?.price
  return (
    <li className="flex items-center justify-between gap-3 rounded-[10px] border-l-4 border-(--module) bg-surface p-4">
      <div className="min-w-0">
        <p className="font-medium">{service.name}</p>
        <p className="flex items-center gap-1 text-caption text-ink-muted">
          <Clock aria-hidden className="size-3.5" />
          Khoảng {service.durationMinutes} phút
        </p>
      </div>
      {price === undefined
        ? <span className="text-ink-muted">Không áp dụng cho {vehicleLabel(vehicle)}</span>
        : <Money value={price} className="font-display text-lg font-semibold" />}
    </li>
  )
}

function PackageList({ packages }: { packages: ShopWashPackage[] }) {
  return (
    <section>
      <h2 className="mb-1 font-display text-block font-semibold">Gói rửa xe trả trước</h2>
      <p className="mb-2 text-ink-muted">Mua tại quầy khi bạn đến rửa xe.</p>
      <ul className="grid gap-2 sm:grid-cols-2">
        {packages.map((p) => (
          <li key={p.id} className="flex flex-col gap-1 rounded-[10px] bg-surface p-4">
            <span className="font-medium">{p.name}</span>
            <span className="text-caption text-ink-muted">
              {p.uses} lần {p.serviceName.toLowerCase()} · dùng trong {p.validDays} ngày
              {p.vehicleType && ` · xe ${vehicleLabel(p.vehicleType)}`}
            </span>
            <Money value={p.price} className="font-display text-lg font-semibold" />
          </li>
        ))}
      </ul>
    </section>
  )
}
