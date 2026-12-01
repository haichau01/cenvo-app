/** Customer shop address; the shop app runs on its own domain (dev: port 5180 of this host). */
export const shopUrl: string =
  (import.meta.env.VITE_SHOP_URL as string | undefined) ?? `${window.location.protocol}//${window.location.hostname}:5180`

/** What a table's QR opens: the shop's ordering page for that table of this branch. */
export const tableOrderUrl = (branchId: string, qrToken: string) => `${shopUrl}/ca-phe/ban/${branchId}/${qrToken}`
