<script setup lang="ts">
import { ElInput, ElButton, ElTable, ElTableColumn, ElPagination, ElAlert } from 'element-plus'
import { computed, ref, watch, onMounted } from 'vue'
import { changed, errorText, get, query, type Row, type Page } from '../api/client'
export interface Column {
  key: string
  label: string
  width?: number
  minWidth?: number
  date?: boolean
  format?: (row: Row) => string
}
const props = withDefaults(
  defineProps<{
    path: string
    columns: Column[]
    filters?: Record<string, unknown>
    searchPlaceholder?: string
    refreshKey?: number
  }>(),
  { searchPlaceholder: '搜索编码、名称或追溯码' },
)
const search = ref(''),
  page = ref(1),
  pageSize = ref(20),
  total = ref(0),
  loading = ref(false),
  items = ref<Row[]>([]),
  sortBy = ref(''),
  sortDirection = ref('asc')
const failure = ref('')
const emit = defineEmits<{ loaded: [items: Row[]] }>()
const sortableKeys = computed(() => {
  const path = props.path.split('?')[0] ?? ''
  if (path.endsWith('/telemetry')) return ['collectedAt', 'rawValue', 'value', 'quality']
  if (path.endsWith('/tags')) return ['code', 'name', 'address', 'dataType', 'scale']
  if (path.endsWith('/events') || path === '/device-events')
    return ['occurredAt', 'level', 'eventType']
  const allowed: Record<string, string[]> = {
    '/organizations': ['code', 'name', 'kind'],
    '/products': ['code', 'name', 'trackingMode'],
    '/processes': ['code', 'name', 'standardCycleSeconds'],
    '/defects': ['code', 'name', 'severity'],
    '/routes': ['code', 'name'],
    '/users': ['userName', 'displayName'],
    '/roles': ['code', 'name'],
    '/audit-logs': ['occurredAt', 'actorName', 'action', 'entityType'],
    '/work-orders': ['workOrderNo', 'planQuantity', 'plannedStart', 'status'],
    '/operations': ['trackingCode', 'startedAt', 'status'],
    '/wip': ['trackingCode', 'startedAt', 'status'],
    '/production-reports': [
      'createdAt',
      'inputQuantity',
      'goodQuantity',
      'ngQuantity',
      'reworkQuantity',
      'workSeconds',
    ],
    '/dispatches': ['quantity', 'shift'],
    '/devices': ['code', 'name', 'state', 'lastHeartbeatAt'],
    '/vision/stations': ['stationCode', 'stationName'],
    '/vision/cameras': ['code', 'name', 'providerType'],
    '/vision/recipes': ['code', 'name'],
    '/vision/inspections': ['capturedAt', 'trackingCode', 'status', 'processingTimeMs'],
    '/qms/inspections': ['inspectedAt', 'trackingCode', 'result', 'reviewStatus'],
    '/qms/analysis': ['inspectedAt', 'result', 'reviewStatus'],
  }
  return allowed[path] ?? []
})
let loadId = 0
async function reload() {
  const id = ++loadId
  loading.value = true
  try {
    const result = await get<Page>(
      `${props.path}${props.path.includes('?') ? '&' : '?'}${query({ search: search.value, page: page.value, pageSize: pageSize.value, sortBy: sortBy.value, sortDirection: sortDirection.value, ...props.filters })}`,
    )
    if (id === loadId) {
      failure.value = ''
      items.value = result.items
      total.value = result.total
      emit('loaded', items.value)
    }
  } catch (error) {
    if (id === loadId) failure.value = errorText(error)
  } finally {
    if (id === loadId) loading.value = false
  }
}
function reset() {
  page.value = 1
  void reload()
}
function sort(change: { prop: string; order: string | null }) {
  sortBy.value = change.prop
  sortDirection.value = change.order === 'descending' ? 'desc' : 'asc'
  reset()
}
watch(
  () => props.path,
  () => {
    sortBy.value = ''
    sortDirection.value = 'asc'
    search.value = ''
    reset()
  },
)
watch(() => props.filters, reset, { deep: true })
watch(() => [props.refreshKey, changed.value], reload)
onMounted(reload)
defineExpose({ reload, reset, items })
</script>
<template>
  <div class="data-toolbar">
    <el-input
      v-model="search"
      :placeholder="searchPlaceholder"
      clearable
      @keyup.enter="reset"
      @clear="reset"
      class="search-input"
    /><el-button @click="reset">搜索</el-button
    ><el-button @click="reload" :loading="loading">刷新</el-button><slot name="toolbar" />
  </div>
  <el-alert v-if="failure" :title="failure" type="error" show-icon :closable="false" />
  <el-table
    :data="items"
    v-loading="loading"
    stripe
    border
    @sort-change="sort"
    empty-text="暂无符合条件的记录"
    table-layout="auto"
  >
    <el-table-column
      v-for="column in columns"
      :key="column.key"
      :prop="column.key"
      :label="column.label"
      :width="column.width"
      :min-width="column.minWidth ?? 115"
      :sortable="sortableKeys.includes(column.key) ? 'custom' : false"
      show-overflow-tooltip
    >
      <template #default="{ row }"
        ><slot :name="column.key" :row="row"
          ><span>{{ column.format ? column.format(row) : (row[column.key] ?? '—') }}</span></slot
        ></template
      >
    </el-table-column>
    <el-table-column v-if="$slots.actions" label="操作" min-width="180" fixed="right"
      ><template #default="{ row }"
        ><div class="table-actions"><slot name="actions" :row="row" /></div></template
    ></el-table-column>
  </el-table>
  <el-pagination
    v-model:current-page="page"
    v-model:page-size="pageSize"
    :page-sizes="[20, 50, 100]"
    :total="total"
    layout="total, sizes, prev, pager, next"
    @current-change="reload"
    @size-change="reset"
  />
</template>
