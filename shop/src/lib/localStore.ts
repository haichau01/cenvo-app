import { useSyncExternalStore } from 'react'

/**
 * A small value kept in localStorage and shared by every component that reads it.
 * Storage can be blocked (private browsing): then the value lives for this page only.
 */
export function localStore<T>(key: string, fallback: T) {
  const listeners = new Set<() => void>()
  let memory: T | undefined
  let cachedRaw: string | null | undefined
  let cachedValue = fallback

  function read(): T {
    if (memory !== undefined) return memory
    let raw: string | null = null
    try {
      raw = localStorage.getItem(key)
    } catch {
      return fallback
    }
    if (raw !== cachedRaw) {
      cachedRaw = raw
      cachedValue = raw ? (JSON.parse(raw) as T) : fallback
    }
    return cachedValue
  }

  function write(value: T) {
    try {
      localStorage.setItem(key, JSON.stringify(value))
      memory = undefined
    } catch {
      memory = value
    }
    listeners.forEach((notify) => notify())
  }

  function subscribe(notify: () => void) {
    listeners.add(notify)
    return () => listeners.delete(notify)
  }

  return {
    read,
    write,
    update: (change: (value: T) => T) => write(change(read())),
    use: () => useSyncExternalStore(subscribe, read),
  }
}
