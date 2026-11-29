import type { AssetDetail, AssetInput } from '@/lib/api/types'

/** Form state of a machine record: numbers as typed, converted on submit. */
export interface AssetForm {
  code: string
  name: string
  category: string
  serialNumber: string
  supplier: string
  purchasedOn: string
  purchasePrice: number
  salvageValue: number
  usefulMonths: string
  warrantyUntil: string
  note: string
  openingRunHours: string
}

export function emptyAssetForm(today: string): AssetForm {
  return {
    code: '', name: '', category: '', serialNumber: '', supplier: '', purchasedOn: today, purchasePrice: 0, salvageValue: 0,
    usefulMonths: '36', warrantyUntil: '', note: '', openingRunHours: '',
  }
}

export function assetFormFrom(asset: AssetDetail): AssetForm {
  return {
    code: asset.code, name: asset.name, category: asset.category ?? '', serialNumber: asset.serialNumber ?? '',
    supplier: asset.supplier ?? '', purchasedOn: asset.purchasedOn, purchasePrice: asset.purchasePrice,
    salvageValue: asset.salvageValue, usefulMonths: String(asset.usefulMonths), warrantyUntil: asset.warrantyUntil ?? '',
    note: asset.note ?? '', openingRunHours: '',
  }
}

export function toAssetInput(form: AssetForm): AssetInput {
  const orNull = (value: string) => value.trim() || null
  return {
    code: form.code, name: form.name, category: orNull(form.category), serialNumber: orNull(form.serialNumber),
    supplier: orNull(form.supplier), purchasedOn: form.purchasedOn, purchasePrice: form.purchasePrice,
    salvageValue: form.salvageValue, usefulMonths: Number(form.usefulMonths), warrantyUntil: orNull(form.warrantyUntil),
    note: orNull(form.note), openingRunHours: form.openingRunHours === '' ? null : Number(form.openingRunHours),
  }
}
