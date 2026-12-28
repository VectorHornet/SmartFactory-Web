import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import { auth, changed, realtimeStatus } from './client'
let connection: HubConnection | null = null
let refreshTimer: number | undefined
let reconnectTimer: number | undefined
let generation = 0
export async function stopRealtime() {
  generation++
  window.clearTimeout(refreshTimer)
  window.clearTimeout(reconnectTimer)
  const previous = connection
  connection = null
  if (previous) await previous.stop()
  realtimeStatus.value = '未连接'
}
function retry(expected: number) {
  if (expected !== generation || !auth.session) return
  window.clearTimeout(reconnectTimer)
  reconnectTimer = window.setTimeout(() => {
    if (expected === generation && auth.session) void startRealtime()
  }, 10000)
}
export async function startRealtime() {
  await stopRealtime()
  if (!auth.session) return
  const expected = generation
  const current = new HubConnectionBuilder()
    .withUrl('/hubs/factory', { accessTokenFactory: () => auth.session?.accessToken ?? '' })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .configureLogging(LogLevel.Error)
    .build()
  connection = current
  current.on('changed', () => {
    if (expected !== generation) return
    window.clearTimeout(refreshTimer)
    refreshTimer = window.setTimeout(() => changed.value++, 250)
  })
  current.onreconnecting(() => {
    if (expected === generation) realtimeStatus.value = '正在重连'
  })
  current.onreconnected(() => {
    if (expected === generation) {
      realtimeStatus.value = '实时已连接'
      changed.value++
    }
  })
  current.onclose(() => {
    if (expected === generation) {
      realtimeStatus.value = '实时未连接，正在重试'
      retry(expected)
    }
  })
  try {
    await current.start()
    if (expected === generation) realtimeStatus.value = '实时已连接'
  } catch {
    if (expected === generation) {
      realtimeStatus.value = '实时未连接，正在重试'
      retry(expected)
    }
  }
}
