<script setup lang="ts">
import {
  ElButton,
  ElAlert,
  ElTable,
  ElTableColumn,
  ElSelect,
  ElOption,
  ElDialog,
  ElDrawer,
  ElDescriptions,
  ElDescriptionsItem,
} from 'element-plus'
import { computed, onMounted, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import StatusTag from '../components/StatusTag.vue'
import type { Field } from '../components/RecordForm.vue'
import {
  all,
  can,
  downloadApi,
  formatDate,
  get,
  optionLabel,
  post,
  put,
  showError,
  type Row,
} from '../api/client'
import { label, pageContext } from '../composables/navigation'
const table = ref<InstanceType<typeof DataTable>>(),
  products = ref<Row[]>([]),
  organizations = ref<Row[]>([]),
  routes = ref<Row[]>([]),
  routeVersions = ref<Row[]>([]),
  selected = ref<Row>(),
  dialog = ref(false),
  dispatchDialog = ref(false),
  steps = ref<Row[]>([]),
  detail = ref<Row>(),
  dispatches = ref<Row[]>([]),
  status = ref(String(pageContext.value.status ?? '')),
  importErrors = ref<Row[]>([]),
  importing = ref(false)
const lines = computed(() => organizations.value.filter((x) => x.kind === 'Line' && x.isEnabled)),
  stations = computed(() =>
    organizations.value.filter(
      (x) =>
        x.kind === 'Station' &&
        x.isEnabled &&
        (!selected.value || x.parentId === selected.value.lineId),
    ),
  )
const filters = computed(() => ({ ...pageContext.value, status: status.value }))
const columns = [
  { key: 'workOrderNo', label: '工单号', minWidth: 175 },
  { key: 'productName', label: '产品' },
  { key: 'lineName', label: '产线' },
  { key: 'planQuantity', label: '计划数量' },
  { key: 'completedQuantity', label: '完成数量' },
  { key: 'goodQuantity', label: '良品数' },
  { key: 'status', label: '状态' },
  { key: 'plannedStart', label: '计划开始', format: (row: Row) => formatDate(row.plannedStart) },
]
const fields = computed<Field[]>(() => [
  { key: 'workOrderNo', label: '工单号', required: true, disabled: !!selected.value },
  {
    key: 'productId',
    label: '产品',
    type: 'select',
    required: true,
    options: products.value
      .filter((x) => x.isEnabled)
      .map((x) => ({ label: optionLabel(x), value: x.id })),
  },
  {
    key: 'routeVersionId',
    label: '已发布工艺版本',
    type: 'select',
    required: true,
    options: routeVersions.value.map((x) => ({
      label: `${x.routeCode} v${x.number} · ${products.value.find((p) => p.id === x.productId)?.name ?? ''}`,
      value: x.id,
    })),
  },
  {
    key: 'lineId',
    label: '产线',
    type: 'select',
    required: true,
    options: lines.value.map((x) => ({ label: optionLabel(x), value: x.id })),
  },
  { key: 'planQuantity', label: '计划数量', type: 'number', min: 1, required: true },
  { key: 'plannedStart', label: '计划开始时间', type: 'date', required: true },
  { key: 'plannedEnd', label: '计划结束时间', type: 'date', required: true },
])
const dispatchFields = computed<Field[]>(() => [
  {
    key: 'stationId',
    label: '执行工位',
    type: 'select',
    required: true,
    options: stations.value.map((x) => ({ label: optionLabel(x), value: x.id })),
  },
  {
    key: 'stepId',
    label: '工序步骤',
    type: 'select',
    required: true,
    options: steps.value.map((x) => ({
      label: `${x.sequence}. ${x.processName ?? x.stationType}`,
      value: x.id,
    })),
  },
  {
    key: 'quantity',
    label: '派工数量',
    type: 'number',
    required: true,
    min: 1,
    max: selected.value?.planQuantity,
  },
  { key: 'shift', label: '班次', required: true },
])
async function loadOptions() {
  try {
    ;[products.value, organizations.value, routes.value] = await Promise.all([
      all('/products'),
      all('/organizations'),
      all('/routes'),
    ])
    const groups = await Promise.all(
      routes.value
        .filter((x) => x.isEnabled)
        .map(async (route) => {
          const result = await get<Row[] | { items: Row[] }>(`/routes/${route.id}/versions`)
          return (Array.isArray(result) ? result : result.items)
            .filter((x) => x.status === 'Published')
            .map((x) => ({ ...x, routeCode: route.code, productId: route.productId }))
        }),
    )
    routeVersions.value = groups.flat()
  } catch (error) {
    showError(error)
  }
}
function edit(row?: Row) {
  selected.value = row ? { ...row } : undefined
  dialog.value = true
}
async function save(values: Row) {
  if (new Date(values.plannedEnd) <= new Date(values.plannedStart))
    throw new Error('计划结束时间必须晚于开始时间。')
  const route = routeVersions.value.find((x) => x.id === values.routeVersionId)
  if (!route || route.productId !== values.productId)
    throw new Error('请选择与该产品对应的已发布工艺版本。')
  await (selected.value
    ? put(`/work-orders/${selected.value.id}`, values)
    : post('/work-orders', values))
  ElMessage.success('工单已保存')
}
async function transition(row: Row, action: string) {
  try {
    let reason = ''
    if (['pause', 'cancel', 'complete'].includes(action)) {
      const result = await ElMessageBox.prompt(
        '请填写操作原因；操作人和时间将记录在审计中。',
        `${({ pause: '暂停', cancel: '取消', complete: '完成' } as Row)[action]}工单`,
        {
          inputType: 'textarea',
          inputValidator: (value) => value.trim().length > 0 || '原因不能为空',
          type: 'warning',
        },
      )
      reason = result.value
    } else
      await ElMessageBox.confirm(
        `确认${action === 'publish' ? '发布' : '恢复'}工单 ${row.workOrderNo}？`,
        '确认操作',
        { type: 'warning' },
      )
    await post(`/work-orders/${row.id}/${action}`, { version: row.version, reason })
    ElMessage.success('操作已完成')
    table.value?.reload()
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  }
}
async function openDispatch(row: Row) {
  selected.value = row
  try {
    const result = await get<Row[] | { items: Row[] }>(`/work-orders/${row.id}/steps`)
    steps.value = Array.isArray(result) ? result : result.items
    dispatchDialog.value = true
  } catch (error) {
    showError(error)
  }
}
async function dispatch(values: Row) {
  await post(`/work-orders/${selected.value!.id}/dispatch`, {
    ...values,
    version: selected.value!.version,
  })
  ElMessage.success('已派工')
}
async function showDetail(row: Row) {
  try {
    detail.value = await get(`/work-orders/${row.id}`)
    dispatches.value = await all(`/work-orders/${row.id}/dispatch`)
  } catch (error) {
    showError(error)
  }
}
async function importCsv(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return
  importing.value = true
  importErrors.value = []
  try {
    if (file.size > 2 * 1024 * 1024) throw new Error('CSV文件不能超过2MiB。')
    await ElMessageBox.confirm(`导入 ${file.name}？任一行校验失败时整批不写入。`, '确认导入', {
      type: 'warning',
    })
    const result = await post<Row>('/work-orders/import', { content: await file.text() })
    importErrors.value = result.errors ?? []
    if (!importErrors.value.length) {
      ElMessage.success(`已导入 ${result.imported} 张工单`)
      table.value?.reload()
    }
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  } finally {
    importing.value = false
    input.value = ''
  }
}
onMounted(loadOptions)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>工单管理</h1>
        <p>创建、发布并派工，按受控状态流转推进生产。</p>
      </div>
      <div v-if="can('production.plan')" class="button-row">
        <el-button
          @click="
            () => {
              downloadApi('/work-orders/import-template', 'SmartFactory-work-orders.csv').catch(
                showError,
              )
            }
          "
          >CSV模板</el-button
        ><label class="file-button" :class="{ disabled: importing }"
          >{{ importing ? '正在导入' : '导入CSV'
          }}<input
            type="file"
            accept=".csv,text/csv"
            :disabled="importing"
            @change="importCsv" /></label
        ><el-button type="primary" @click="edit()">新建工单</el-button>
      </div>
    </div>
    <el-alert
      v-if="importErrors.length"
      title="导入未完成，以下行存在错误，整批未写入。"
      type="error"
      show-icon
    /><el-table v-if="importErrors.length" :data="importErrors" border
      ><el-table-column prop="row" label="行号" /><el-table-column
        prop="field"
        label="字段" /><el-table-column prop="message" label="错误"
    /></el-table>
    <div class="card table-card">
      <div class="filter-row">
        <span>工单状态</span
        ><el-select v-model="status" clearable placeholder="全部状态"
          ><el-option
            v-for="value in [
              'Draft',
              'Published',
              'InProduction',
              'Paused',
              'Completed',
              'Cancelled',
            ]"
            :key="value"
            :label="label(value)"
            :value="value"
        /></el-select>
      </div>
      <DataTable ref="table" path="/work-orders" :columns="columns" :filters="filters"
        ><template #status="{ row }"><StatusTag :value="row.status" /></template
        ><template #actions="{ row }"
          ><el-button link type="primary" @click="showDetail(row)">详情</el-button
          ><template v-if="can('production.plan')"
            ><el-button v-if="row.status === 'Draft'" link type="primary" @click="edit(row)"
              >编辑</el-button
            ><el-button
              v-if="row.status === 'Draft'"
              link
              type="primary"
              @click="transition(row, 'publish')"
              >发布</el-button
            ><el-button
              v-if="['Published', 'InProduction'].includes(row.status)"
              link
              type="primary"
              @click="openDispatch(row)"
              >派工</el-button
            ><el-button
              v-if="row.status === 'InProduction'"
              link
              type="warning"
              @click="transition(row, 'pause')"
              >暂停</el-button
            ><el-button
              v-if="row.status === 'Paused'"
              link
              type="primary"
              @click="transition(row, 'resume')"
              >恢复</el-button
            ><el-button
              v-if="row.status === 'InProduction'"
              link
              type="success"
              @click="transition(row, 'complete')"
              >完成</el-button
            ><el-button
              v-if="!['Completed', 'Cancelled'].includes(row.status)"
              link
              type="danger"
              @click="transition(row, 'cancel')"
              >取消</el-button
            ></template
          ></template
        ></DataTable
      >
    </div>
    <el-dialog
      v-model="dialog"
      :title="selected ? '编辑工单' : '创建工单'"
      width="620px"
      destroy-on-close
      ><RecordForm
        :fields="fields"
        :initial="selected"
        :submit="save"
        @cancel="dialog = false"
        @saved="
          () => {
            dialog = false
            table?.reload()
          }
        " /></el-dialog
    ><el-dialog
      v-model="dispatchDialog"
      :title="`派工 · ${selected?.workOrderNo}`"
      width="580px"
      destroy-on-close
      ><RecordForm
        :fields="dispatchFields"
        :submit="dispatch"
        @cancel="dispatchDialog = false"
        @saved="
          () => {
            dispatchDialog = false
            table?.reload()
          }
        " /></el-dialog
    ><el-drawer :model-value="!!detail" title="工单详情" size="760px" @close="detail = undefined"
      ><el-descriptions v-if="detail" :column="2" border
        ><el-descriptions-item label="工单">{{ detail.workOrderNo }}</el-descriptions-item
        ><el-descriptions-item label="产品">{{ detail.productName }}</el-descriptions-item
        ><el-descriptions-item label="产线">{{ detail.lineName }}</el-descriptions-item
        ><el-descriptions-item label="追溯">{{ detail.trackingMode }}</el-descriptions-item
        ><el-descriptions-item label="计划数量">{{ detail.planQuantity }}</el-descriptions-item
        ><el-descriptions-item label="完成数量">{{ detail.completedQuantity }}</el-descriptions-item
        ><el-descriptions-item label="状态"
          ><StatusTag :value="detail.status" /></el-descriptions-item
        ><el-descriptions-item label="更新时间">{{
          formatDate(detail.updatedAt)
        }}</el-descriptions-item></el-descriptions
      >
      <h3 class="section-heading">派工明细</h3>
      <el-table :data="dispatches" border empty-text="暂无派工"
        ><el-table-column prop="stationCode" label="工位" /><el-table-column
          prop="sequence"
          label="工序顺序" /><el-table-column prop="quantity" label="数量" /><el-table-column
          prop="shift"
          label="班次" /></el-table
    ></el-drawer>
  </section>
</template>
