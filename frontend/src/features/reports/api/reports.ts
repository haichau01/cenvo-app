import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type {
  ConsumptionDto, EquipmentReport, InventoryReport, ProfitReport, RetailReport, SalesSummary, ShiftDto, StaffReport, WashSalesSummary,
} from '@/lib/api/types'
import type { MonthRange } from '../lib/months'
import type { Period } from '../lib/period'

const range = (period: Period) => `from=${period.from}&to=${period.to}`

// Reports only read; keepPreviousData keeps numbers on screen while switching periods instead of flashing skeletons.
export const useSalesSummary = (period: Period) => useQuery({
  queryKey: ['reports', 'cafe-sales', period],
  queryFn: () => apiFetch<SalesSummary>(`/api/reports/cafe-sales?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useShifts = (period: Period) => useQuery({
  queryKey: ['reports', 'shifts', period],
  queryFn: () => apiFetch<ShiftDto[]>(`/api/cafe/shifts?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useConsumption = (period: Period) => useQuery({
  queryKey: ['reports', 'consumption', period],
  queryFn: () => apiFetch<ConsumptionDto[]>(`/api/inventory/consumption?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useWashSalesSummary = (period: Period) => useQuery({
  queryKey: ['reports', 'carwash-sales', period],
  queryFn: () => apiFetch<WashSalesSummary>(`/api/reports/carwash-sales?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useRetailReport = (period: Period) => useQuery({
  queryKey: ['reports', 'retail', period],
  queryFn: () => apiFetch<RetailReport>(`/api/reports/retail?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useStaffReport = (period: Period) => useQuery({
  queryKey: ['reports', 'staff', period],
  queryFn: () => apiFetch<StaffReport>(`/api/reports/staff?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useEquipmentReport = (period: Period) => useQuery({
  queryKey: ['reports', 'equipment', period],
  queryFn: () => apiFetch<EquipmentReport>(`/api/reports/equipment?${range(period)}`),
  placeholderData: keepPreviousData,
})

export const useInventoryReport = (slowDays: number) => useQuery({
  queryKey: ['reports', 'inventory', slowDays],
  queryFn: () => apiFetch<InventoryReport>(`/api/reports/inventory?slowDays=${slowDays}`),
  placeholderData: keepPreviousData,
})

/** Months are sent as their first day; the server takes whole calendar months. */
export const useProfitReport = (months: MonthRange) => useQuery({
  queryKey: ['reports', 'profit', months],
  queryFn: () => apiFetch<ProfitReport>(`/api/reports/profit?from=${months.from}-01&to=${months.to}-01`),
  placeholderData: keepPreviousData,
})
