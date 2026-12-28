import { ref } from 'vue'
export const currentPage = ref(location.hash.replace(/^#\/?/, '') || 'dashboard')
export const pageContext = ref<Record<string, unknown>>({})
export function navigate(page: string, context: Record<string, unknown> = {}) {
  pageContext.value = context
  currentPage.value = page
  location.hash = `/${page}`
}
window.addEventListener('hashchange', () => {
  const page = location.hash.replace(/^#\/?/, '') || 'dashboard'
  if (currentPage.value !== page) {
    pageContext.value = {}
    currentPage.value = page
  }
})
export function todayRange(): [string, string] {
  const date = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'Asia/Shanghai',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(new Date())
  const start = new Date(`${date}T00:00:00+08:00`)
  return [start.toISOString(), new Date(start.getTime() + 86400000).toISOString()]
}
export const names: Record<string, string> = {
  Draft: '草稿',
  Published: '已发布',
  InProduction: '生产中',
  Paused: '暂停',
  Completed: '已完成',
  Cancelled: '已取消',
  Running: '运行',
  Idle: '待机',
  Fault: '故障',
  Offline: '离线',
  Unknown: '未知',
  OK: '合格',
  NG: '不合格',
  REVIEW: '待复核',
  Pending: '待复核',
  PendingReview: '待复核',
  ConfirmNG: '确认不良',
  FalsePositive: '误报',
  Rework: '返工',
  Scrap: '报废',
  Release: '放行',
  Released: '已放行',
  InProgress: '执行中',
  Active: '执行中',
  Accepted: '已接受',
  ReworkRequired: '待返工',
  Quarantined: '已隔离',
  Good: '正常',
  Bad: '无效',
  Information: '信息',
  Info: '信息',
  Alarm: '报警',
  Warning: '警告',
  Error: '错误',
  Critical: '严重',
  Simulator: '模拟器',
  ModbusTcp: 'Modbus TCP',
  FileReplay: '文件回放',
  Simulated: '模拟相机',
  Factory: '工厂',
  Workshop: '车间',
  Line: '产线',
  Station: '工位',
}
export const label = (value: unknown) => names[String(value)] ?? String(value ?? '—')
