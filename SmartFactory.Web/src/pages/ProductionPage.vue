<script setup lang="ts">
import { ElButton, ElTabs, ElTabPane, ElSelect, ElOption, ElDialog } from 'element-plus'
import { computed, onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import StatusTag from '../components/StatusTag.vue'
import type { Field } from '../components/RecordForm.vue'
import { all, can, formatDate, get, optionLabel, post, showError, type Row } from '../api/client'
import { navigate, pageContext } from '../composables/navigation'
const tab = ref('wip'),
  table = ref<InstanceType<typeof DataTable>>(),
  startDialog = ref(false),
  reportDialog = ref(false),
  selected = ref<Row>(),
  dispatches = ref<Row[]>([]),
  devices = ref<Row[]>([]),
  workOrders = ref<Row[]>([]),
  organizations = ref<Row[]>([]),
  workOrderId = ref(String(pageContext.value.workOrderId ?? '')),
  stationId = ref(String(pageContext.value.stationId ?? ''))
const filters = computed(() => ({
  ...pageContext.value,
  workOrderId: workOrderId.value,
  stationId: stationId.value,
}))
const columns = computed(() =>
  tab.value === 'dispatches'
    ? [
        { key: 'workOrderNo', label: '工单' },
        { key: 'stationCode', label: '工位' },
        { key: 'sequence', label: '工序顺序' },
        { key: 'quantity', label: '派工数量' },
        { key: 'shift', label: '班次' },
      ]
    : tab.value === 'production-reports'
      ? [
          { key: 'workOrderNo', label: '工单' },
          { key: 'trackingCode', label: 'SN / 批次' },
          { key: 'inputQuantity', label: '投入' },
          { key: 'goodQuantity', label: '良品' },
          { key: 'ngQuantity', label: '不良' },
          { key: 'reworkQuantity', label: '返工' },
          { key: 'workSeconds', label: '工时（秒）' },
          { key: 'pauseSeconds', label: '已扣暂停（秒）' },
          { key: 'createdAt', label: '报工时间', format: (row: Row) => formatDate(row.createdAt) },
        ]
      : [
          { key: 'workOrderNo', label: '工单', minWidth: 170 },
          { key: 'trackingCode', label: 'SN / 批次', minWidth: 160 },
          { key: 'stationCode', label: '工位' },
          { key: 'sequence', label: '工序顺序' },
          { key: 'quantity', label: '数量' },
          { key: 'attempt', label: '执行次数' },
          { key: 'status', label: '状态' },
          { key: 'startedAt', label: '开工时间', format: (row: Row) => formatDate(row.startedAt) },
        ],
)
const startFields = computed<Field[]>(() => [
  {
    key: 'dispatchId',
    label: '工位派工',
    type: 'select',
    required: true,
    options: dispatches.value.map((x) => ({
      label: `${x.workOrderNo} · ${x.stationCode} · 工序${x.sequence} · ${x.shift}`,
      value: x.id,
    })),
  },
  {
    key: 'trackingCode',
    label: '产品SN / 批次号',
    required: true,
    hint: '扫码或输入追溯码；SN按件开工，批次按实际投入数量开工。',
  },
  { key: 'quantity', label: '投入数量', type: 'number', min: 1, default: 1, required: true },
  {
    key: 'deviceId',
    label: '关联设备',
    type: 'select',
    options: devices.value
      .filter((x) => x.isEnabled)
      .map((x) => ({ label: optionLabel(x), value: x.id })),
  },
])
const reportFields: Field[] = [
  { key: 'inputQuantity', label: '投入数量', type: 'number', min: 1, required: true },
  { key: 'goodQuantity', label: '良品数量', type: 'number', required: true },
  { key: 'ngQuantity', label: '不良数量', type: 'number', required: true },
  { key: 'reworkQuantity', label: '返工数量', type: 'number', required: true },
  {
    key: 'workSeconds',
    label: '有效工时（秒）',
    type: 'number',
    min: 0,
    required: true,
    hint: '不包含工单暂停时间；投入=良品+不良+返工。',
  },
]
async function loadOptions() {
  try {
    const [dispatchOptions, orders, organizationsResult, lookups] = await Promise.all([
      all('/dispatches'),
      all('/work-orders'),
      all('/organizations'),
      get<Row>('/business/options'),
    ])
    dispatches.value = dispatchOptions
    workOrders.value = orders
    organizations.value = organizationsResult
    devices.value = lookups.devices ?? []
  } catch (error) {
    showError(error)
  }
}
async function start(values: Row) {
  if (!values.deviceId) values.deviceId = null
  await post('/operations/start', values)
  await loadOptions()
  ElMessage.success('已开工')
}
async function report(values: Row) {
  if (
    Number(values.inputQuantity) !==
    Number(values.goodQuantity) + Number(values.ngQuantity) + Number(values.reworkQuantity)
  )
    throw new Error('投入数量必须等于良品、不良及返工数量之和。')
  await post('/production-reports', {
    ...values,
    operationId: selected.value!.id,
    version: selected.value!.version,
  })
  ElMessage.success('已报工')
}
function openReport(row: Row) {
  selected.value = row
  reportDialog.value = true
}
onMounted(loadOptions)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>生产执行</h1>
        <p>扫码开工、工位报工与在制品查询。</p>
      </div>
      <el-button
        v-if="can('production.execute')"
        type="primary"
        @click="
          () => {
            loadOptions()
            startDialog = true
          }
        "
        >扫码 / 开工</el-button
      >
    </div>
    <el-tabs v-model="tab"
      ><el-tab-pane label="在制品 WIP" name="wip" /><el-tab-pane
        label="工序履历"
        name="operations" /><el-tab-pane label="派工列表" name="dispatches" /><el-tab-pane
        label="报工记录"
        name="production-reports"
    /></el-tabs>
    <div class="card table-card">
      <div class="filter-row">
        <el-select v-model="workOrderId" filterable clearable placeholder="全部工单"
          ><el-option
            v-for="row in workOrders"
            :key="row.id"
            :label="row.workOrderNo"
            :value="row.id" /></el-select
        ><el-select v-model="stationId" filterable clearable placeholder="全部工位"
          ><el-option
            v-for="row in organizations.filter((x) => x.kind === 'Station')"
            :key="row.id"
            :label="optionLabel(row)"
            :value="row.id"
        /></el-select>
      </div>
      <DataTable ref="table" :path="`/${tab}`" :columns="columns" :filters="filters"
        ><template #status="{ row }"><StatusTag :value="row.status" /></template
        ><template #actions="{ row }"
          ><el-button
            v-if="row.trackingCode"
            link
            type="primary"
            @click="navigate('trace', { trackingCode: row.trackingCode })"
            >追溯</el-button
          ><el-button
            v-if="
              can('production.execute') &&
              ['wip', 'operations'].includes(tab) &&
              !row.endedAt &&
              row.status === 'Active'
            "
            link
            type="primary"
            @click="openReport(row)"
            >报工</el-button
          ><el-button
            v-if="can('production.execute') && tab === 'dispatches'"
            link
            type="primary"
            @click="
              () => {
                selected = row
                startDialog = true
              }
            "
            >开工</el-button
          ></template
        ></DataTable
      >
    </div>
    <el-dialog v-model="startDialog" title="工位开工" width="600px" destroy-on-close
      ><RecordForm
        :fields="startFields"
        :initial="
          selected?.dispatchId
            ? selected
            : tab === 'dispatches' && selected
              ? { dispatchId: selected.id, quantity: 1 }
              : undefined
        "
        :submit="start"
        @cancel="startDialog = false"
        @saved="
          () => {
            startDialog = false
            selected = undefined
            table?.reload()
          }
        " /></el-dialog
    ><el-dialog
      v-model="reportDialog"
      :title="`报工 · ${selected?.trackingCode}`"
      width="580px"
      destroy-on-close
      ><RecordForm
        :fields="reportFields"
        :initial="{
          inputQuantity: selected?.quantity ?? 1,
          goodQuantity: selected?.quantity ?? 1,
          ngQuantity: 0,
          reworkQuantity: 0,
          workSeconds: 0,
        }"
        :submit="report"
        @cancel="reportDialog = false"
        @saved="
          () => {
            reportDialog = false
            table?.reload()
          }
        "
    /></el-dialog>
  </section>
</template>
