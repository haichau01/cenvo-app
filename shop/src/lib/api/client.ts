/** API error. `message` is the backend's Vietnamese sentence — show it to the customer verbatim. */
export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

const NETWORK_ERROR = 'Không kết nối được. Kiểm tra mạng rồi thử lại.'
const TOO_MANY = 'Bạn thao tác hơi nhanh. Đợi một phút rồi thử lại.'
const SERVER_ERROR = 'Hệ thống đang bận. Thử lại sau ít phút.'

/** Calls the public shop API (`/api/shop/...`). Customers are anonymous: no token is sent. */
export async function shopFetch<T>(path: `/${string}`): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api/shop${path}`, { headers: { Accept: 'application/json' } })
  } catch {
    throw new ApiError(0, NETWORK_ERROR)
  }
  if (response.ok) return (await response.json()) as T
  throw new ApiError(response.status, await errorMessage(response))
}

async function errorMessage(response: Response): Promise<string> {
  if (response.status === 429) return TOO_MANY
  const body = (await response.json().catch(() => null)) as { message?: string; title?: string } | null
  return body?.message ?? body?.title ?? SERVER_ERROR
}
