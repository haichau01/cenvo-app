/** Query keys of the appliance sales module: [module, resource, params]. */
export const retailKeys = {
  all: ['retail'] as const,
  products: (groupId: string | null) => ['retail', 'products', { groupId }] as const,
  serials: (productId: string) => ['retail', 'serials', productId] as const,
  groups: ['retail', 'groups'] as const,
  groupPrices: (groupId: string) => ['retail', 'group-prices', groupId] as const,
  customers: (q: string, owingOnly: boolean) => ['retail', 'customers', { q, owingOnly }] as const,
  customer: (id: string) => ['retail', 'customer', id] as const,
  invoices: (filter: object) => ['retail', 'invoices', filter] as const,
  invoice: (id: string) => ['retail', 'invoice', id] as const,
  cashbook: (filter: object) => ['retail', 'cashbook', filter] as const,
  receivables: ['retail', 'receivables'] as const,
  payables: ['retail', 'payables'] as const,
  warrantyLookup: (q: string) => ['retail', 'warranty-lookup', q] as const,
  claims: (status: string) => ['retail', 'claims', status] as const,
}
