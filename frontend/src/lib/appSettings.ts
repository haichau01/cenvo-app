import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { apiFetch } from '@/lib/api/client'
import type { AppSettings, AppSettingsInput } from '@/lib/api/types'

const DEFAULT_NAME = 'Cenvo'
/** Last known brand on this device, so the header doesn't flash the default on reload. */
const NAME_KEY = 'cenvo.appName'
const LOGO_KEY = 'cenvo.logoUrl'
const appSettingsKey = ['app-settings'] as const

/** Chain-wide settings; readable before login (the login screen shows the name and logo). */
export function useAppSettings() {
  return useQuery({
    queryKey: appSettingsKey,
    queryFn: async () => {
      const settings = await apiFetch<AppSettings>('/api/app-settings', { anonymous: true })
      localStorage.setItem(NAME_KEY, settings.appName)
      if (settings.logoUrl) localStorage.setItem(LOGO_KEY, settings.logoUrl)
      else localStorage.removeItem(LOGO_KEY)
      return settings
    },
    staleTime: 10 * 60_000,
  })
}

export interface Brand {
  name: string
  /** Versioned public URL of the uploaded logo; null = default module stripes. */
  logoUrl: string | null
}

export function useBrand(): Brand {
  const settings = useAppSettings().data
  if (settings) return { name: settings.appName, logoUrl: settings.logoUrl ?? null }
  return { name: localStorage.getItem(NAME_KEY) ?? DEFAULT_NAME, logoUrl: localStorage.getItem(LOGO_KEY) }
}

/** Keeps the browser tab title and icon in sync with the brand. */
export function useAppTitle() {
  const { name, logoUrl } = useBrand()
  useEffect(() => { document.title = name }, [name])
  useEffect(() => {
    if (!logoUrl) return
    const link = document.createElement('link')
    link.rel = 'icon'
    link.href = logoUrl
    document.head.appendChild(link)
    return () => link.remove()
  }, [logoUrl])
}

function useAppSettingsMutation<TVariables>(request: (variables: TVariables) => Promise<void>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => void queryClient.invalidateQueries({ queryKey: appSettingsKey }),
    meta: { inlineError: true },
  })
}

/** Owner only (backend enforces Policies.Admin). */
export const useSaveAppSettings = () =>
  useAppSettingsMutation((input: AppSettingsInput) => apiFetch<void>('/api/app-settings', { method: 'PUT', body: input }))

export const useUploadLogo = () =>
  useAppSettingsMutation(async (file: File) => {
    const form = new FormData()
    form.append('file', await shrinkLogo(file), 'logo.png')
    await apiFetch<void>('/api/app-settings/logo', { method: 'PUT', body: form })
  })

export const useRemoveLogo = () =>
  useAppSettingsMutation(() => apiFetch<void>('/api/app-settings/logo', { method: 'DELETE' }))

/** Longest side of the stored logo — it is shown at most ~40px tall, so 512px stays sharp on any screen. */
const MAX_LOGO_SIDE = 512
/** A file already this small and within MAX_LOGO_SIDE is sent untouched (keeps JPEG/WebP as they are). */
const SEND_AS_IS_BYTES = 256 * 1024

/** Scales a large picture down and re-encodes it as PNG (keeps transparency). Falls back to the original file. */
async function shrinkLogo(file: File): Promise<Blob> {
  try {
    const bitmap = await createImageBitmap(file)
    const scale = Math.min(1, MAX_LOGO_SIDE / Math.max(bitmap.width, bitmap.height))
    if (scale === 1 && file.size <= SEND_AS_IS_BYTES) {
      bitmap.close()
      return file
    }
    const canvas = document.createElement('canvas')
    canvas.width = Math.round(bitmap.width * scale)
    canvas.height = Math.round(bitmap.height * scale)
    canvas.getContext('2d')!.drawImage(bitmap, 0, 0, canvas.width, canvas.height)
    bitmap.close()
    return await new Promise<Blob>((resolve, reject) =>
      canvas.toBlob((blob) => (blob ? resolve(blob) : reject(new Error('encode'))), 'image/png'))
  } catch {
    return file
  }
}
