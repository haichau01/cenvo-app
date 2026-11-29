/** Query keys of the equipment module: [module, resource, params]. */
export const equipmentKeys = {
  all: ['equipment'] as const,
  assets: (includeRetired: boolean) => ['equipment', 'assets', { includeRetired }] as const,
  asset: (id: string) => ['equipment', 'asset', id] as const,
  options: ['equipment', 'options'] as const,
  due: ['equipment', 'due'] as const,
  works: (filter: object) => ['equipment', 'works', filter] as const,
  work: (id: string) => ['equipment', 'work', id] as const,
  offerings: ['equipment', 'offerings'] as const,
  parts: ['equipment', 'parts'] as const,
}
