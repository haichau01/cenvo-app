import { useAppTitle } from '@/lib/appSettings'

/** Renders nothing; keeps the browser tab title equal to the app name. */
export function AppTitle() {
  useAppTitle()
  return null
}
