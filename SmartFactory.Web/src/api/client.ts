import { reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'

export type Row = Record<string, any>
export interface Page<T = Row> {
  items: T[]
  total: number
  page: number
  pageSize: number
}
export interface User {
  id: string
  userName: string
  displayName: string
  roles: string[]
  permissions: string[]
}
interface Session {
  accessToken: string
  expiresAt: string
  user: User
}
const storageKey = 'smartfactory.session'
const pendingKeys = new Map<string, string>()
function savedSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(storageKey)
    if (!raw) return null
    const saved = JSON.parse(raw) as Session
    if (
      !saved.accessToken ||
      !saved.user?.id ||
      !Array.isArray(saved.user.permissions) ||
      !Array.isArray(saved.user.roles) ||
      Date.parse(saved.expiresAt) <= Date.now()
    )
      return null
    return saved
  } catch {
    return null
  }
}
export const auth = reactive<{ session: Session | null; initialized: boolean }>({
  session: savedSession(),
  initialized: false,
})
export const changed = ref(0)
export const realtimeStatus = ref('未连接')
export const can = (permission: string) =>
  auth.session?.user.permissions.includes(permission) ?? false
export const hasAny = (...permissions: string[]) => permissions.some(can)
export function setSession(session: Session | null) {
  auth.session = session
  if (session) sessionStorage.setItem(storageKey, JSON.stringify(session))
  else {
    sessionStorage.removeItem(storageKey)
    pendingKeys.clear()
  }
}
export class RequestError extends Error {
  constructor(
    message: string,
    readonly code: string,
    readonly traceId: string,
    readonly details: unknown,
    readonly status: number,
  ) {
    super(message)
  }
}
export function errorText(error: unknown): string {
  return error instanceof RequestError
    ? `${error.message}${error.traceId ? `（TraceId：${error.traceId}）` : ''}`
    : error instanceof Error
      ? error.message
      : '操作失败，请重试。'
}
export const showError = (error: unknown) =>
  ElMessage.error({ message: errorText(error), duration: 7000, showClose: true })
export function query(values: Record<string, unknown>): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(values))
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value))
  return params.toString()
}
export async function request<T = Row>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (auth.session) headers.set('Authorization', `Bearer ${auth.session.accessToken}`)
  if (init.body && !(init.body instanceof FormData)) headers.set('Content-Type', 'application/json')
  let fingerprint: string | undefined
  if (init.method && !['GET', 'HEAD'].includes(init.method)) {
    if (typeof init.body === 'string' && !path.startsWith('/auth/')) {
      const digest = await crypto.subtle.digest(
        'SHA-256',
        new TextEncoder().encode(`${auth.session?.user.id}:${init.method}:${path}:${init.body}`),
      )
      fingerprint = Array.from(new Uint8Array(digest), (byte) =>
        byte.toString(16).padStart(2, '0'),
      ).join('')
    }
    const key =
      headers.get('Idempotency-Key') ??
      (fingerprint ? pendingKeys.get(fingerprint) : undefined) ??
      crypto.randomUUID()
    headers.set('Idempotency-Key', key)
    if (fingerprint) pendingKeys.set(fingerprint, key)
  }
  const controller = new AbortController()
  const timeout = window.setTimeout(() => controller.abort(), 30000)
  try {
    let response: Response
    try {
      response = await fetch(`/api/v1${path}`, { ...init, headers, signal: controller.signal })
    } catch (error) {
      // Retry a mutating network failure with the same key; server rejects changed payloads.
      if (init.method && !['GET', 'HEAD'].includes(init.method) && !controller.signal.aborted)
        response = await fetch(`/api/v1${path}`, { ...init, headers, signal: controller.signal })
      else throw error
    }
    if (response.status === 204) {
      if (fingerprint) pendingKeys.delete(fingerprint)
      return undefined as T
    }
    const contentType = response.headers.get('content-type') ?? ''
    const body: Row | null = contentType.includes('json') ? ((await response.json()) as Row) : null
    if (!response.ok) {
      if (fingerprint && response.status < 500) pendingKeys.delete(fingerprint)
      if (response.status === 401) setSession(null)
      throw new RequestError(
        body?.message ?? `请求失败（HTTP ${response.status}）`,
        body?.code ?? `HTTP_${response.status}`,
        body?.traceId ?? response.headers.get('X-Trace-Id') ?? '',
        body?.details,
        response.status,
      )
    }
    if (fingerprint) pendingKeys.delete(fingerprint)
    return body as T
  } catch (error) {
    if (error instanceof RequestError) throw error
    throw new Error(
      controller.signal.aborted ? '请求超时，请重试。' : '无法连接服务，请检查网络后重试。',
    )
  } finally {
    window.clearTimeout(timeout)
  }
}
export const get = <T = Row>(path: string) => request<T>(path)
export const post = <T = Row>(path: string, body: unknown = {}) =>
  request<T>(path, { method: 'POST', body: JSON.stringify(body) })
export const put = <T = Row>(path: string, body: unknown) =>
  request<T>(path, { method: 'PUT', body: JSON.stringify(body) })
export async function all(path: string): Promise<Row[]> {
  const items: Row[] = []
  for (let page = 1; page <= 1000; page++) {
    const result = await get<Page>(
      `${path}${path.includes('?') ? '&' : '?'}pageSize=200&page=${page}`,
    )
    items.push(...result.items)
    if (items.length >= result.total || result.items.length === 0) return items
  }
  throw new Error('选项数量过大，请缩小筛选范围。')
}
export async function login(userName: string, password: string) {
  setSession(await post<Session>('/auth/login', { userName, password }))
}
export async function logout() {
  try {
    await post('/auth/logout')
  } finally {
    setSession(null)
  }
}
export async function validateSession() {
  if (auth.session) {
    try {
      const user = await get<User>('/auth/me')
      setSession({ ...auth.session, user })
    } catch (error) {
      if (error instanceof RequestError && error.status === 401) setSession(null)
      else showError(error)
    }
  }
  auth.initialized = true
}
export const formatDate = (value: unknown) =>
  !value
    ? '—'
    : new Intl.DateTimeFormat('zh-CN', {
        timeZone: 'Asia/Shanghai',
        dateStyle: 'short',
        timeStyle: 'medium',
        hour12: false,
      }).format(new Date(String(value)))
export const optionLabel = (row: Row) =>
  `${row.code ?? row.workOrderNo ?? row.userName ?? ''} ${row.name ?? row.displayName ?? ''}`.trim()
export async function protectedBlob(uri: string): Promise<string> {
  const url = new URL(uri, location.origin)
  if (url.origin !== location.origin) throw new Error('证据文件地址无效。')
  const response = await fetch(url, {
    headers: auth.session ? { Authorization: `Bearer ${auth.session.accessToken}` } : {},
  })
  if (!response.ok)
    throw new Error(
      response.status === 404
        ? '证据文件缺失，请联系管理员核查归档。'
        : `证据读取失败（HTTP ${response.status}）。`,
    )
  return URL.createObjectURL(await response.blob())
}
export async function downloadApi(path: string, name: string): Promise<void> {
  const response = await fetch(`/api/v1${path}`, {
    headers: auth.session ? { Authorization: `Bearer ${auth.session.accessToken}` } : {},
  })
  if (!response.ok) throw new Error(`下载失败（HTTP ${response.status}）`)
  const uri = URL.createObjectURL(await response.blob())
  const link = document.createElement('a')
  link.href = uri
  link.download = name
  link.click()
  window.setTimeout(() => URL.revokeObjectURL(uri), 1000)
}
