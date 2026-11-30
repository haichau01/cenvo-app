/**
 * Random id for client-only keys (pending bill lines, draft rows) — never sent to the server as an identity.
 * `crypto.randomUUID` exists only in secure contexts (HTTPS, localhost); a phone opening the app over plain
 * http on the LAN lacks it, so fall back to `getRandomValues`, which works everywhere.
 */
export function localId(): string {
  if (typeof crypto.randomUUID === 'function') return crypto.randomUUID()
  const bytes = crypto.getRandomValues(new Uint8Array(16))
  return Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('')
}
