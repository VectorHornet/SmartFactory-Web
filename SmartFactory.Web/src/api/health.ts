export type HealthStatus = 'Healthy' | 'Degraded' | 'Unhealthy'

export interface HealthCheck {
  name: string
  status: HealthStatus
  description?: string
}

export interface HealthResponse {
  status: HealthStatus
  service?: string
  checkedAt: string
  checks?: HealthCheck[]
}

export interface ApiError {
  code: string
  message: string
  traceId: string
  details: unknown
}

export class HealthRequestError extends Error {
  constructor(
    message: string,
    readonly traceId?: string,
  ) {
    super(message)
    this.name = 'HealthRequestError'
  }
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function isHealthStatus(value: unknown): value is HealthStatus {
  return value === 'Healthy' || value === 'Degraded' || value === 'Unhealthy'
}

function isHealthResponse(value: unknown): value is HealthResponse {
  if (!isObject(value) || !isHealthStatus(value.status) || typeof value.checkedAt !== 'string') {
    return false
  }

  if (!Number.isFinite(Date.parse(value.checkedAt))) return false
  if (value.service !== undefined && typeof value.service !== 'string') return false

  return (
    value.checks === undefined ||
    (Array.isArray(value.checks) &&
      value.checks.every(
        (check: unknown) =>
          isObject(check) &&
          typeof check.name === 'string' &&
          isHealthStatus(check.status) &&
          (check.description === undefined || typeof check.description === 'string'),
      ))
  )
}

export async function fetchHealth(path: '/health/live' | '/health/ready'): Promise<HealthResponse> {
  const controller = new AbortController()
  const timeout = window.setTimeout(() => controller.abort(), 8_000)

  try {
    const response = await fetch(path, {
      signal: controller.signal,
      headers: { Accept: 'application/json' },
      cache: 'no-store',
    })
    const body: unknown = await response.json().catch(() => null)

    // Readiness HTTP 503 carries the actual dependency state, rather than a successful result.
    if (
      (response.ok || (path === '/health/ready' && response.status === 503)) &&
      isHealthResponse(body)
    ) {
      return body
    }

    const traceId = response.headers.get('X-Trace-Id') ?? undefined
    if (isObject(body) && typeof body.message === 'string') {
      throw new HealthRequestError(
        body.message,
        typeof body.traceId === 'string' ? body.traceId : traceId,
      )
    }

    throw new HealthRequestError(
      response.ok
        ? '服务返回的数据格式不符合健康检查约定。'
        : `服务请求失败（HTTP ${response.status}）。`,
      traceId,
    )
  } catch (error) {
    if (error instanceof HealthRequestError) throw error
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw new HealthRequestError('连接超时，请确认 API 已启动后重试。')
    }

    throw new HealthRequestError('无法连接 API，请确认服务已启动后重试。')
  } finally {
    window.clearTimeout(timeout)
  }
}
