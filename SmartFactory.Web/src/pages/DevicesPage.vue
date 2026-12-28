<script setup lang="ts">
import {
  ElButton,
  ElTabs,
  ElTabPane,
  ElSelect,
  ElOption,
  ElDialog,
  ElInputNumber,
  ElDrawer,
  ElDatePicker,
  ElTag,
} from 'element-plus'
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import StatusTag from '../components/StatusTag.vue'
import ChartPanel from '../components/ChartPanel.vue'
import type { Field } from '../components/RecordForm.vue'
import {
  all,
  can,
  changed,
  errorText,
  formatDate,
  get,
  optionLabel,
  post,
  put,
  query,
  showError,
  type Row,
} from '../api/client'
import { fetchHealth } from '../api/health'
import type { HealthResponse } from '../api/health'
import { label, pageContext, todayRange } from '../composables/navigation'
const table = ref<InstanceType<typeof DataTable>>(),
  eventTable = ref<InstanceType<typeof DataTable>>(),
  tagTable = ref<InstanceType<typeof DataTable>>(),
  tab = ref('devices'),
  organizations = ref<Row[]>([]),
  device = ref<Row>(),
  editing = ref<Row>(),
  deviceDialog = ref(false),
  tag = ref<Row>(),
  tagDialog = ref(false),
  deviceTab = ref('telemetry'),
  tags = ref<Row[]>([]),
  telemetry = ref<Row[]>([]),
  period = ref<[string, string]>(todayRange()),
  tagCode = ref(''),
  state = ref(String(pageContext.value.state ?? '')),
  level = ref(''),
  mapping = ref<Row[]>([]),
  testing = ref(false)
const topologyLoading = ref(false)
const topologyCheckedAt = ref<string>()
const apiHealth = ref<HealthResponse>()
const apiHealthError = ref('')
const deviceRecords = ref<Row[]>()
const deviceRecordsError = ref('')
const visionRecord = ref<Row>()
const visionRecordsTotal = ref<number>()
const visionRecordsError = ref('')
const heartbeatRecords = computed(
  () => deviceRecords.value?.filter((row) => row.lastHeartbeatAt) ?? [],
)
const latestHeartbeat = computed(() =>
  heartbeatRecords.value.reduce<string | undefined>(
    (latest, row) =>
      !latest || Date.parse(row.lastHeartbeatAt) > Date.parse(latest)
        ? row.lastHeartbeatAt
        : latest,
    undefined,
  ),
)
let topologyRefresh: number | undefined
async function loadTopology() {
  if (topologyLoading.value) return
  topologyLoading.value = true
  const results = await Promise.allSettled([
    fetchHealth('/health/live'),
    all('/devices'),
    can('vision.read')
      ? get<Row>('/vision/inspections?page=1&pageSize=1&sortBy=capturedAt&sortDirection=desc')
      : Promise.resolve(null),
  ])
  const [health, devices, inspections] = results
  apiHealth.value = health.status === 'fulfilled' ? health.value : undefined
  apiHealthError.value = health.status === 'rejected' ? errorText(health.reason) : ''
  deviceRecords.value = devices.status === 'fulfilled' ? devices.value : undefined
  deviceRecordsError.value = devices.status === 'rejected' ? errorText(devices.reason) : ''
  visionRecord.value =
    inspections.status === 'fulfilled' ? inspections.value?.items?.[0] : undefined
  visionRecordsTotal.value =
    inspections.status === 'fulfilled' && inspections.value ? inspections.value.total : undefined
  visionRecordsError.value = inspections.status === 'rejected' ? errorText(inspections.reason) : ''
  topologyCheckedAt.value = new Date().toISOString()
  topologyLoading.value = false
}
const eventPath = computed(() =>
  device.value ? `/devices/${device.value.id}/events` : '/device-events',
)
const filters = computed(() => ({ ...pageContext.value, state: state.value })),
  eventFilters = computed(() => ({ level: level.value, ...pageContext.value }))
const deviceColumns = [
  { key: 'code', label: '设备编码' },
  { key: 'name', label: '名称' },
  { key: 'stationCode', label: '工位' },
  { key: 'protocol', label: '协议', format: (row: Row) => label(row.protocol) },
  { key: 'state', label: '运行状态' },
  {
    key: 'lastHeartbeatAt',
    label: '最近心跳',
    format: (row: Row) => formatDate(row.lastHeartbeatAt),
  },
  { key: 'openAlarmCount', label: '未闭告警' },
  { key: 'isEnabled', label: '采集', format: (row: Row) => (row.isEnabled ? '启用' : '停用') },
]
const eventColumns = [
  { key: 'occurredAt', label: '发生时间', format: (row: Row) => formatDate(row.occurredAt) },
  { key: 'deviceCode', label: '设备' },
  { key: 'eventType', label: '事件类型' },
  { key: 'level', label: '级别' },
  { key: 'message', label: '事件说明', minWidth: 200 },
  {
    key: 'acknowledgedAt',
    label: '确认时间',
    format: (row: Row) => formatDate(row.acknowledgedAt),
  },
  { key: 'clearedAt', label: '恢复 / 关闭时间', format: (row: Row) => formatDate(row.clearedAt) },
]
const tagColumns = [
  { key: 'code', label: '点位编码' },
  { key: 'name', label: '名称' },
  { key: 'area', label: '地址区' },
  { key: 'address', label: '地址' },
  { key: 'dataType', label: '数据类型' },
  { key: 'scale', label: '换算系数' },
  { key: 'isStateTag', label: '状态点', format: (row: Row) => (row.isStateTag ? '是' : '否') },
]
const deviceFields = computed<Field[]>(() => [
  { key: 'code', label: '设备编码', required: true, disabled: !!editing.value },
  { key: 'name', label: '设备名称', required: true },
  { key: 'model', label: '型号', required: true },
  {
    key: 'deviceType',
    label: '设备类型',
    type: 'select',
    required: true,
    options: ['PLC', 'CNC', 'Sensor', 'Vision'].map((value) => ({
      label: ({ PLC: 'PLC', CNC: '数控机床', Sensor: '传感器', Vision: '视觉工位' } as Row)[value],
      value,
    })),
  },
  {
    key: 'stationId',
    label: '所属工位',
    type: 'select',
    required: true,
    options: organizations.value
      .filter((x) => x.kind === 'Station')
      .map((x) => ({ label: optionLabel(x), value: x.id })),
  },
  {
    key: 'protocol',
    label: '采集协议',
    type: 'select',
    required: true,
    options: [
      { label: 'Modbus TCP（只读）', value: 'ModbusTcp' },
      { label: '模拟器', value: 'Simulator' },
    ],
  },
  { key: 'host', label: '主机地址', required: true, default: '127.0.0.1' },
  { key: 'port', label: '端口', type: 'number', min: 1, max: 65535, default: 1502, required: true },
  { key: 'unitId', label: '单元ID', type: 'number', min: 1, max: 247, default: 1, required: true },
  {
    key: 'pollIntervalMs',
    label: '轮询周期（毫秒）',
    type: 'number',
    min: 100,
    max: 60000,
    default: 1000,
    required: true,
  },
  {
    key: 'offlineThresholdSeconds',
    label: '离线阈值（秒）',
    type: 'number',
    min: 3,
    default: 10,
    required: true,
  },
  { key: 'isEnabled', label: '参与采集', type: 'switch' },
])
const tagFields: Field[] = [
  { key: 'code', label: '点位编码', required: true },
  { key: 'name', label: '点位名称', required: true },
  {
    key: 'area',
    label: '地址区',
    type: 'select',
    required: true,
    options: [
      { label: '线圈 Coil', value: 'Coil' },
      { label: '离散输入 DiscreteInput', value: 'DiscreteInput' },
      { label: '保持寄存器 HoldingRegister', value: 'HoldingRegister' },
      { label: '输入寄存器 InputRegister', value: 'InputRegister' },
    ],
  },
  { key: 'address', label: '地址（零基）', type: 'number', min: 0, max: 65535, required: true },
  {
    key: 'dataType',
    label: '数据类型',
    type: 'select',
    required: true,
    options: ['Boolean', 'UInt16', 'Int16', 'UInt32', 'Int32', 'Float32'].map((value) => ({
      label: value,
      value,
    })),
  },
  {
    key: 'byteOrder',
    label: '字节序',
    type: 'select',
    default: 'ABCD',
    required: true,
    options: ['ABCD', 'BADC', 'CDAB', 'DCBA'].map((value) => ({ label: value, value })),
  },
  { key: 'scale', label: '换算系数', type: 'number', min: -1000000, default: 1, required: true },
  {
    key: 'pollIntervalMs',
    label: '轮询周期（毫秒）',
    type: 'number',
    min: 100,
    default: 1000,
    required: true,
  },
  { key: 'isStateTag', label: '用于运行状态映射', type: 'switch', default: false },
  { key: 'isEnabled', label: '启用状态', type: 'switch' },
]
const telemetryFilters = computed(() => ({
  from: period.value?.[0],
  to: period.value?.[1],
  tagCode: tagCode.value,
}))
const trendOption = computed(() => {
  const codes = [...new Set(telemetry.value.map((row) => row.tagCode))]
  return {
    color: ['#2879df', '#13a57b', '#e99b32', '#b06dd6'],
    tooltip: { trigger: 'axis' },
    legend: { data: codes, type: 'scroll' },
    grid: { left: 65, right: 25, top: 40, bottom: 45 },
    xAxis: { type: 'time' },
    yAxis: { type: 'value' },
    series: codes.map((code) => ({
      name: code,
      type: 'line',
      showSymbol: false,
      connectNulls: false,
      data: telemetry.value
        .filter((row) => row.tagCode === code)
        .map((row) => [row.collectedAt, row.quality === 'Good' ? row.value : null]),
    })),
  }
})
async function loadOrganizations() {
  try {
    organizations.value = await all('/organizations')
  } catch (error) {
    showError(error)
  }
}
function openEdit(row?: Row) {
  editing.value = row
  let values: Row = { 0: 'Idle', 1: 'Running', 2: 'Fault' }
  try {
    if (row?.stateMappingJson) values = JSON.parse(row.stateMappingJson)
  } catch {
    /* re-enter invalid legacy mapping */
  }
  mapping.value = Object.entries(values).map(([rawValue, state]) => ({
    rawValue: Number(rawValue),
    state,
  }))
  deviceDialog.value = true
}
async function saveDevice(values: Row) {
  if (editing.value)
    await ElMessageBox.confirm(
      '保存设备连接、采集周期与状态映射变更？配置修改将写入审计。',
      '确认设备配置',
      { type: 'warning' },
    )
  if (new Set(mapping.value.map((row) => row.rawValue)).size !== mapping.value.length)
    throw new Error('状态映射原始值不能重复。')
  values.stateMappingJson = JSON.stringify(
    Object.fromEntries(mapping.value.map((row) => [row.rawValue, row.state])),
  )
  await (editing.value ? put(`/devices/${editing.value.id}`, values) : post('/devices', values))
  ElMessage.success('设备配置已保存')
}
async function detail(row: Row) {
  try {
    device.value = await get(`/devices/${row.id}`)
    tags.value = await all(`/devices/${row.id}/tags`)
    await loadTrend()
  } catch (error) {
    showError(error)
  }
}
async function saveTag(values: Row) {
  if (tag.value)
    await ElMessageBox.confirm('确认保存点位地址、类型与换算配置？', '确认点位配置', {
      type: 'warning',
    })
  await (tag.value
    ? put(`/devices/${device.value!.id}/tags/${tag.value.id}`, values)
    : post(`/devices/${device.value!.id}/tags`, values))
  tags.value = await all(`/devices/${device.value!.id}/tags`)
  ElMessage.success('点位已保存')
}
async function loadTrend() {
  if (!device.value || deviceTab.value !== 'telemetry') return
  try {
    telemetry.value = await all(
      `/devices/${device.value.id}/telemetry?${query(telemetryFilters.value)}`,
    )
  } catch (error) {
    showError(error)
  }
}
async function connectionTest() {
  if (!device.value) return
  testing.value = true
  try {
    const result = await post<Row>(`/devices/${device.value.id}/connection-test`)
    await ElMessageBox.alert(
      result.message ??
        result.description ??
        (result.connected ? '只读连接测试通过' : '已完成只读连接测试，请查看设备状态。'),
      '连接测试',
      { type: result.connected === false ? 'warning' : 'success' },
    )
  } catch (error) {
    showError(error)
  } finally {
    testing.value = false
  }
}
async function handleEvent(row: Row, action: string) {
  try {
    const result = await ElMessageBox.prompt(
      '请输入处理说明，操作人和时间由系统记录。',
      action === 'close' ? '关闭告警' : '确认告警',
      { inputType: 'textarea', inputValidator: (value) => !!value.trim() || '处理说明不能为空' },
    )
    await post(`/device-events/${row.id}/${action}`, { version: row.version, reason: result.value })
    ElMessage.success('已处理')
    eventTable.value?.reload()
    table.value?.reload()
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  }
}
watch(
  () => [period.value, tagCode.value, deviceTab.value, changed.value],
  () => void loadTrend(),
  { deep: true },
)
watch(changed, () => {
  if (topologyRefresh !== undefined) return
  topologyRefresh = window.setTimeout(() => {
    topologyRefresh = undefined
    void loadTopology()
  }, 2000)
})
onMounted(() => {
  void loadOrganizations()
  void loadTopology()
})
onBeforeUnmount(() => window.clearTimeout(topologyRefresh))
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>设备与集成监控</h1>
        <p>统一查看设备连接、只读数据点、运行状态和告警事件。</p>
      </div>
      <el-button v-if="can('devices.manage')" type="primary" @click="openEdit()"
        >注册设备</el-button
      >
    </div>
    <section class="card integration-topology" aria-labelledby="topology-title">
      <div class="section-toolbar">
        <div>
          <h2 id="topology-title">系统集成拓扑</h2>
          <p class="muted">外部接口预留与现场只读采集、视觉检测归档关系</p>
        </div>
        <el-button :loading="topologyLoading" size="small" @click="loadTopology"
          >刷新状态</el-button
        >
      </div>
      <div class="topology-layout" :aria-busy="topologyLoading">
        <article class="topology-node topology-external">
          <el-tag type="info" effect="plain">接口预留</el-tag>
          <h3>ERP / WMS 外部系统</h3>
          <p>REST API / CSV 扩展点</p>
          <small>V1.0 不建设外部业务系统</small>
        </article>
        <div class="topology-arrow" aria-label="外部系统接口连接到平台"><span>→</span></div>
        <article class="topology-node topology-platform">
          <el-tag
            :type="apiHealthError ? 'danger' : apiHealth?.status === 'Healthy' ? 'success' : 'info'"
            effect="light"
            >{{
              apiHealthError
                ? '检查失败'
                : apiHealth?.status === 'Healthy'
                  ? 'API可响应'
                  : '尚未检查'
            }}</el-tag
          >
          <h3>SmartFactory API</h3>
          <p>MES Lite · QMS · 追溯</p>
          <small>{{ apiHealthError || `检查时间 ${formatDate(apiHealth?.checkedAt)}` }}</small>
        </article>
        <div class="topology-branch" aria-label="平台与设备网关、视觉工作站分别交换业务数据">
          <span>↔</span><span>↔</span>
        </div>
        <div class="topology-edge-nodes">
          <article class="topology-node topology-gateway">
            <div>
              <h3>只读设备网关</h3>
              <el-tag type="info" effect="plain">Modbus TCP / 模拟器</el-tag>
            </div>
            <p v-if="deviceRecords">
              有心跳记录 {{ heartbeatRecords.length }} / {{ deviceRecords.length }} 台设备
            </p>
            <p v-else>{{ deviceRecordsError ? '设备记录读取失败' : '正在读取设备记录' }}</p>
            <small>{{ deviceRecordsError || `最近设备心跳 ${formatDate(latestHeartbeat)}` }}</small>
          </article>
          <article class="topology-node topology-vision">
            <div>
              <h3>视觉工作站</h3>
              <el-tag type="info" effect="plain">图片回放 / OpenCV</el-tag>
            </div>
            <p v-if="!can('vision.read')">无检测记录读取权限</p>
            <p v-else-if="visionRecordsTotal !== undefined">
              已归档 {{ visionRecordsTotal }} 条检测
            </p>
            <p v-else>{{ visionRecordsError ? '检测记录读取失败' : '正在读取检测记录' }}</p>
            <small v-if="can('vision.read')">{{
              visionRecordsError || `最近检测时间 ${formatDate(visionRecord?.capturedAt)}`
            }}</small>
            <small v-else>使用具备视觉查看权限的账户查询归档结果</small>
          </article>
        </div>
      </div>
      <p class="topology-caption">
        来源：API存活检查、设备心跳明细和持久检测记录。心跳与归档时间不表示网关或视觉客户端当前在线。检查于
        {{ formatDate(topologyCheckedAt) }}。
      </p>
    </section>
    <el-tabs v-model="tab"
      ><el-tab-pane label="设备台账" name="devices" /><el-tab-pane
        label="集成事件与告警"
        name="events"
    /></el-tabs>
    <div class="card table-card">
      <template v-if="tab === 'devices'"
        ><div class="filter-row">
          <el-select v-model="state" clearable placeholder="全部设备状态"
            ><el-option
              v-for="value in ['Running', 'Idle', 'Fault', 'Offline', 'Unknown']"
              :key="value"
              :label="label(value)"
              :value="value"
          /></el-select>
        </div>
        <DataTable ref="table" path="/devices" :columns="deviceColumns" :filters="filters"
          ><template #state="{ row }"><StatusTag :value="row.state" /></template
          ><template #actions="{ row }"
            ><el-button link type="primary" @click="detail(row)">点位 / 趋势</el-button
            ><el-button v-if="can('devices.manage')" link type="primary" @click="openEdit(row)"
              >配置</el-button
            ></template
          ></DataTable
        ></template
      ><template v-else
        ><div class="filter-row">
          <el-select v-model="level" clearable placeholder="全部事件级别"
            ><el-option
              v-for="value in ['Info', 'Warning', 'Alarm']"
              :key="value"
              :label="label(value)"
              :value="value"
          /></el-select>
        </div>
        <DataTable
          ref="eventTable"
          path="/device-events"
          :columns="eventColumns"
          :filters="eventFilters"
          ><template #level="{ row }"><StatusTag :value="row.level" /></template
          ><template #actions="{ row }"
            ><template v-if="can('devices.manage')"
              ><el-button
                v-if="row.level === 'Alarm' && !row.acknowledgedAt"
                type="primary"
                link
                @click="handleEvent(row, 'acknowledge')"
                >确认</el-button
              ><el-button
                v-if="row.level === 'Alarm' && !row.clearedAt"
                type="warning"
                link
                @click="handleEvent(row, 'close')"
                >关闭</el-button
              ></template
            ></template
          ></DataTable
        ></template
      >
    </div>
    <el-dialog
      v-model="deviceDialog"
      :title="editing ? '编辑设备配置' : '注册设备'"
      width="680px"
      destroy-on-close
      ><RecordForm
        :fields="deviceFields"
        :initial="editing"
        :submit="saveDevice"
        @cancel="deviceDialog = false"
        @saved="
          () => {
            deviceDialog = false
            table?.reload()
          }
        "
        ><h3 class="section-heading">状态值映射</h3>
        <div v-for="(row, index) in mapping" :key="index" class="mapping-row">
          <el-input-number
            v-model="row.rawValue"
            :min="-32768"
            :max="65535"
            controls-position="right"
          /><span>→</span
          ><el-select v-model="row.state"
            ><el-option
              v-for="value in ['Running', 'Idle', 'Fault', 'Unknown']"
              :key="value"
              :label="label(value)"
              :value="value" /></el-select
          ><el-button link type="danger" @click="mapping.splice(index, 1)">移除</el-button>
        </div>
        <el-button @click="mapping.push({ rawValue: 3, state: 'Unknown' })"
          >添加状态映射</el-button
        ></RecordForm
      ></el-dialog
    >
    <el-drawer
      :model-value="!!device"
      :title="`${device?.code ?? ''} · ${device?.name ?? ''}`"
      size="min(1100px,92vw)"
      @close="device = undefined"
      ><div v-if="device" class="device-summary">
        <StatusTag :value="device.state" /><span
          >{{ device.host }}:{{ device.port }} · {{ label(device.protocol) }}</span
        ><span>最近心跳 {{ formatDate(device.lastHeartbeatAt) }}</span
        ><el-button v-if="can('devices.manage')" :loading="testing" @click="connectionTest"
          >只读连接测试</el-button
        >
      </div>
      <el-tabs v-model="deviceTab"
        ><el-tab-pane label="采集趋势" name="telemetry" /><el-tab-pane
          label="点位配置"
          name="tags" /><el-tab-pane label="设备事件" name="events" /></el-tabs
      ><template v-if="device && deviceTab === 'telemetry'"
        ><div class="filter-row">
          <el-date-picker
            v-model="period"
            type="datetimerange"
            value-format="YYYY-MM-DDTHH:mm:ssZ"
            range-separator="至"
            start-placeholder="开始时间"
            end-placeholder="结束时间"
            :clearable="false"
          /><el-select v-model="tagCode" clearable placeholder="全部点位"
            ><el-option
              v-for="row in tags"
              :key="row.id"
              :label="optionLabel(row)"
              :value="row.code" /></el-select
          ><el-button @click="loadTrend">刷新曲线</el-button>
        </div>
        <ChartPanel :option="trendOption" :empty="!telemetry.length" /><DataTable
          :path="`/devices/${device.id}/telemetry`"
          :filters="telemetryFilters"
          :columns="[
            {
              key: 'collectedAt',
              label: '采集时间',
              format: (row: Row) => formatDate(row.collectedAt),
            },
            { key: 'tagCode', label: '点位' },
            { key: 'rawValue', label: '原始值' },
            { key: 'value', label: '换算值' },
            { key: 'quality', label: '数据质量' },
          ]"
          ><template #quality="{ row }"
            ><StatusTag :value="row.quality" /></template></DataTable></template
      ><DataTable
        v-if="device && deviceTab === 'tags'"
        ref="tagTable"
        :path="`/devices/${device.id}/tags`"
        :columns="tagColumns"
        ><template #toolbar
          ><el-button
            v-if="can('devices.manage')"
            type="primary"
            @click="
              () => {
                tag = undefined
                tagDialog = true
              }
            "
            >添加点位</el-button
          ></template
        ><template #actions="{ row }"
          ><el-button
            v-if="can('devices.manage')"
            link
            type="primary"
            @click="
              () => {
                tag = row
                tagDialog = true
              }
            "
            >编辑</el-button
          ></template
        ></DataTable
      ><DataTable
        v-if="device && deviceTab === 'events'"
        ref="eventTable"
        :path="eventPath"
        :columns="eventColumns"
        ><template #actions="{ row }"
          ><template v-if="can('devices.manage')"
            ><el-button
              v-if="row.level === 'Alarm' && !row.acknowledgedAt"
              type="primary"
              link
              @click="handleEvent(row, 'acknowledge')"
              >确认</el-button
            ><el-button
              v-if="row.level === 'Alarm' && !row.clearedAt"
              type="warning"
              link
              @click="handleEvent(row, 'close')"
              >关闭</el-button
            ></template
          ></template
        ></DataTable
      ></el-drawer
    ><el-dialog
      v-model="tagDialog"
      :title="tag ? '编辑点位' : '添加点位'"
      width="580px"
      destroy-on-close
      ><RecordForm
        :fields="tagFields"
        :initial="tag"
        :submit="saveTag"
        @cancel="tagDialog = false"
        @saved="
          () => {
            tagDialog = false
            tagTable?.reload()
          }
        "
    /></el-dialog>
  </section>
</template>
