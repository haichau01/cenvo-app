import type { components } from './schema'

type Schemas = components['schemas']

export type ShopBranch = Schemas['Cenvo.Modules.Storefront.Application.Branches.ShopBranchDto']
export type ShopMenuItem = Schemas['Cenvo.Modules.Storefront.Application.Cafe.ShopMenuItemDto']
export type ShopWashPriceList = Schemas['Cenvo.Modules.Storefront.Application.CarWash.ShopWashPriceListDto']
export type ShopWashService = Schemas['Cenvo.Modules.Storefront.Application.CarWash.ShopWashServiceDto']
export type ShopWashPackage = Schemas['Cenvo.Modules.Storefront.Application.CarWash.ShopWashPackageDto']
export type VehicleType = Schemas['Cenvo.Modules.CarWash.Domain.VehicleType']
export type ShopProduct = Schemas['Cenvo.Modules.Storefront.Application.Products.ShopProductDto']
export type ShopProductDetail = Schemas['Cenvo.Modules.Storefront.Application.Products.ShopProductDetailDto']
export type ShopCategory = Schemas['Cenvo.Modules.Storefront.Application.Products.ShopCategoryDto']
export type ShopStock = Schemas['Cenvo.Modules.Storefront.Domain.ShopStock']
