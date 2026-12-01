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

interface RequestOptions {
  method?: 'GET' | 'POST'
  body?: unknown
}

/** Calls the public shop API (`/api/shop/...`). Customers are anonymous: no token is sent. */
export async function shopFetch<T>(path: `/${string}`, { method = 'GET', body }: RequestOptions = {}): Promise<T> {
  let response: Response
  try {
    response = await fetch(`/api/shop${path}`, {
      method,
      headers: { Accept: 'application/json', ...(body === undefined ? {} : { 'Content-Type': 'application/json' }) },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, NETWORK_ERROR)
  }
  if (!response.ok) throw new ApiError(response.status, await errorMessage(response))
  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

async function errorMessage(response: Response): Promise<string> {
  if (response.status === 429) return TOO_MANY
  const body = (await response.json().catch(() => null)) as { message?: string; title?: string } | null
  return body?.message ?? body?.title ?? SERVER_ERROR
}
