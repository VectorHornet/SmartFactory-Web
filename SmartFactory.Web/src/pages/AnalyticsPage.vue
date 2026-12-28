<script setup lang="ts">
import {
  ElButton,
  ElTabs,
  ElTabPane,
  ElDatePicker,
  ElSelect,
  ElOption,
  ElTag,
  ElDialog,
  ElDescriptions,
  ElDescriptionsItem,
} from 'element-plus'
import { computed, onMounted, ref, watch } from 'vue'
import ChartPanel from '../components/ChartPanel.vue'
import DataTable from '../components/DataTable.vue'
import StatusTag from '../components/StatusTag.vue'
import QualityAnalysis from './QualityAnalysis.vue'
import {
  all,
  can,
  changed,
  formatDate,
  get,
  optionLabel,
  query,
  showError,
  type Row,
} from '../api/client'
import { currentPage, label, navigate, todayRange } from '../composables/navigation'
const tab = ref('overview'),
  summary = ref<Row>(),
  loading = ref(false),
  period = ref<string[]>(todayRange()),
  products = ref<Row[]>([]),
  organizations = ref<Row[]>([]),
  productId = ref(''),
  factoryId = ref(''),
  workshopId = ref(''),
  lineId = ref(''),
  metricDetail = ref<Row>()
const factories = computed(() => organizations.value.filter((row) => row.kind === 'Factory'))
const workshops = computed(() =>
  organizations.value.filter(
    (row) => row.kind === 'Workshop' && (!factoryId.value || row.parentId === factoryId.value),
  ),
)
const lines = computed(() => {
  const workshopIds = new Set(workshops.value.map((row) => row.id))
  return organizations.value.filter(
    (row) =>
      row.kind === 'Line' &&
      (workshopId.value
        ? row.parentId === workshopId.value
        : !factoryId.value || workshopIds.has(row.parentId)),
  )
})
const filters = computed(() => ({
  from: period.value?.[0],
  to: period.value?.[1],
  productId: productId.value,
  factoryId: factoryId.value,
  workshopId: workshopId.value,
  lineId: lineId.value,
}))
function changeFactory() {
  workshopId.value = ''
  lineId.value = ''
}
function changeWorkshop() {
  lineId.value = ''
  if (workshopId.value) {
    factoryId.value = organizations.value.find((row) => row.id === workshopId.value)?.parentId ?? ''
  }
}
function changeLine() {
  if (!lineId.value) return
  workshopId.value = organizations.value.find((row) => row.id === lineId.value)?.parentId ?? ''
  factoryId.value = organizations.value.find((row) => row.id === workshopId.value)?.parentId ?? ''
}
function percent(metric: Row | undefined) {
  if (!metric || metric.value === null || metric.denominator === 0) return '数据不足'
  return `${Number(metric.value).toFixed(1)}%`
}
const productionOption = computed(() => ({
  color: ['#2879df', '#0eafa4'],
  tooltip: { trigger: 'axis' },
  legend: { data: ['计划数量', '完成数量'], bottom: 0 },
  grid: { left: 55, right: 25, top: 20, bottom: 65 },
  xAxis: {
    type: 'category',
    data: summary.value?.productionTrend?.map((x: Row) => formatDate(x.date).split(' ')[0]) ?? [],
  },
  yAxis: { type: 'value', minInterval: 1 },
  series: [
    {
      name: '计划数量',
      type: 'line',
      smooth: false,
      data: summary.value?.productionTrend?.map((x: Row) => x.planned) ?? [],
    },
    {
      name: '完成数量',
      type: 'line',
      smooth: false,
      data: summary.value?.productionTrend?.map((x: Row) => x.completed) ?? [],
    },
  ],
}))
const stateOption = computed(() => ({
  color: ['#14a77d', '#eba432', '#df5862', '#8e9eb6', '#b4bfd0'],
  tooltip: { trigger: 'item' },
  legend: { bottom: 0 },
  series: [
    {
      type: 'pie',
      radius: ['48%', '71%'],
      center: ['50%', '43%'],
      data:
        summary.value?.deviceStates?.map((x: Row) => ({ name: label(x.state), value: x.count })) ??
        [],
      label: { show: true, formatter: '{b} {c}' },
    },
  ],
}))
const ngOption = computed(() => ({
  color: ['#df5862', '#e8a038', '#2879df'],
  tooltip: { trigger: 'axis' },
  legend: { data: ['NG不合格', 'REVIEW待复核', '检测总任务'], bottom: 0 },
  grid: { left: 55, right: 25, top: 20, bottom: 65 },
  xAxis: {
    type: 'category',
    data: summary.value?.visionNgTrend?.map((x: Row) => formatDate(x.date).split(' ')[0]) ?? [],
  },
  yAxis: { type: 'value', minInterval: 1 },
  series: [
    {
      name: 'NG不合格',
      type: 'bar',
      data: summary.value?.visionNgTrend?.map((x: Row) => x.ng) ?? [],
    },
    {
      name: 'REVIEW待复核',
      type: 'bar',
      data: summary.value?.visionNgTrend?.map((x: Row) => x.review) ?? [],
    },
    {
      name: '检测总任务',
      type: 'line',
      data: summary.value?.visionNgTrend?.map((x: Row) => x.total) ?? [],
    },
  ],
}))
const ngCounts = computed(() => {
  const rows = summary.value?.visionNgTrend ?? []
  return {
    ng: rows.reduce((sum: number, row: Row) => sum + row.ng, 0),
    total: rows.reduce((sum: number, row: Row) => sum + row.total, 0),
  }
})
const ngRate = computed(() =>
  ngCounts.value.total
    ? `${((ngCounts.value.ng / ngCounts.value.total) * 100).toFixed(1)}%`
    : '数据不足',
)
async function load() {
  loading.value = true
  try {
    summary.value = await get(`/analytics/production-summary?${query(filters.value)}`)
  } catch (error) {
    showError(error)
  } finally {
    loading.value = false
  }
}
function drill(page: string, extra: Row = {}) {
  navigate(page, { ...filters.value, ...extra })
}
async function loadOptions() {
  try {
    const [p, o] = await Promise.all([all('/products'), all('/organizations')])
    products.value = p
    organizations.value = o
  } catch (error) {
    showError(error)
  }
}
function metric(name: string, value: Row, formula: string) {
  metricDetail.value = { name, ...value, formula }
}
watch(() => [filters.value, changed.value], load, { deep: true })
onMounted(() => {
  void loadOptions()
  void load()
})
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>{{ currentPage === 'dashboard' ? '生产运营总览' : '数据分析' }}</h1>
        <p>从持久化明细计算生产、设备与质量指标，点击卡片和图表查看来源。</p>
      </div>
      <el-button @click="load" :loading="loading">刷新数据</el-button>
    </div>
    <el-tabs v-if="currentPage === 'analytics' && can('quality.read')" v-model="tab"
      ><el-tab-pane label="综合指标" name="overview" /><el-tab-pane
        label="质量批次分析"
        name="quality"
    /></el-tabs>
    <div v-if="tab === 'quality'" class="card table-card"><QualityAnalysis /></div>
    <template v-else
      ><div class="card filter-card">
        <div class="filter-row multi-filter">
          <el-date-picker
            v-model="period"
            type="datetimerange"
            value-format="YYYY-MM-DDTHH:mm:ssZ"
            range-separator="至"
            start-placeholder="开始时间"
            end-placeholder="结束时间"
            :clearable="false"
          /><el-select
            v-model="factoryId"
            clearable
            filterable
            placeholder="全部工厂"
            aria-label="筛选工厂"
            @change="changeFactory"
            ><el-option
              v-for="row in factories"
              :key="row.id"
              :label="optionLabel(row)"
              :value="row.id" /></el-select
          ><el-select
            v-model="workshopId"
            clearable
            filterable
            placeholder="全部车间"
            aria-label="筛选车间"
            @change="changeWorkshop"
            ><el-option
              v-for="row in workshops"
              :key="row.id"
              :label="optionLabel(row)"
              :value="row.id" /></el-select
          ><el-select
            v-model="lineId"
            clearable
            filterable
            placeholder="全部产线"
            aria-label="筛选产线"
            @change="changeLine"
            ><el-option
              v-for="row in lines"
              :key="row.id"
              :label="optionLabel(row)"
              :value="row.id" /></el-select
          ><el-select v-model="productId" clearable filterable placeholder="全部产品"
            ><el-option
              v-for="row in products"
              :key="row.id"
              :label="optionLabel(row)"
              :value="row.id"
          /></el-select>
        </div>
        <div class="data-provenance">
          <span
            >统计窗口：{{ summary ? formatDate(summary.from) : '—' }} 至
            {{ summary ? formatDate(summary.to) : '—' }}（北京时间）</span
          ><span>更新：{{ summary ? formatDate(summary.updatedAt) : '—' }}</span
          ><el-tag v-if="summary" type="info">{{ summary.dataSource }}</el-tag>
        </div>
      </div>
      <div v-loading="loading" class="kpi-grid">
        <button class="kpi-card" @click="drill('work-orders')">
          <span>计划数量</span
          ><strong>{{ summary?.plannedQuantity ?? '—' }}<small> 件</small></strong>
          <p>已取消工单不计入</p></button
        ><button class="kpi-card green" @click="drill('production')">
          <span>已完成</span
          ><strong>{{ summary?.completedQuantity ?? '—' }}<small> 件</small></strong>
          <p>计划达成率 {{ percent(summary?.achievementRate) }}</p></button
        ><button
          class="kpi-card teal"
          @click="
            () => {
              summary &&
                metric(
                  '设备综合效率 OEE',
                  summary.oee,
                  '可用率 × 性能率 × 质量率；计划时间、停机、节拍及产量数据须齐全。',
                )
            }
          "
        >
          <span>设备综合效率 OEE</span
          ><strong>{{ summary?.oee?.value === null ? '数据不足' : percent(summary?.oee) }}</strong>
          <p>{{ summary?.oee?.missingReason ?? '点击查看指标口径与分子分母' }}</p></button
        ><button
          class="kpi-card amber"
          @click="
            () => {
              can('quality.read')
                ? drill('quality')
                : summary &&
                  metric(
                    '一次合格率',
                    summary.firstPassYield,
                    '首次检验通过数量 ÷ 首次检验总数量；返工通过不回填首次结果。',
                  )
            }
          "
        >
          <span>一次合格率</span><strong>{{ percent(summary?.firstPassYield) }}</strong>
          <p>首检通过 / 首检总量</p>
        </button>
      </div>
      <div class="dashboard-grid">
        <section class="card">
          <div class="section-toolbar">
            <div>
              <h2>生产计划与实际产量</h2>
              <p class="muted">按时间汇总 · 点击下钻到工单</p>
            </div>
          </div>
          <ChartPanel
            :option="productionOption"
            :empty="!summary?.productionTrend?.length"
            @select="drill('work-orders')"
          />
        </section>
        <section class="card">
          <div class="section-toolbar">
            <h2>设备运行状态</h2>
            <el-button v-if="can('devices.read')" link type="primary" @click="drill('devices')"
              >查看设备</el-button
            >
          </div>
          <ChartPanel
            :option="stateOption"
            :empty="!summary?.deviceStates?.some((x: Row) => x.count > 0)"
            @select="
              (params) =>
                can('devices.read') &&
                drill('devices', {
                  state: summary?.deviceStates?.find((x: Row) => label(x.state) === params.name)
                    ?.state,
                })
            "
          />
        </section>
      </div>
      <div class="secondary-metrics">
        <button
          class="mini-metric card"
          @click="
            () => {
              can('quality.read')
                ? drill('quality', { status: 'NG' })
                : summary &&
                  metric(
                    '不良率',
                    summary.defectRate,
                    '不良数量 ÷ 总检验数量，按工序检验件次统计。',
                  )
            }
          "
        >
          <span>不良率（检验件次）</span><strong>{{ percent(summary?.defectRate) }}</strong></button
        ><button
          class="mini-metric card"
          @click="
            () => {
              summary &&
                metric(
                  '设备在线率',
                  summary.onlineRate,
                  '查询区间在线时长 ÷ 应监控时长；不是当前在线设备占比。',
                )
            }
          "
        >
          <span>设备在线率（时长）</span><strong>{{ percent(summary?.onlineRate) }}</strong></button
        ><button
          class="mini-metric card"
          @click="can('vision.read') && drill('vision', { status: 'NG' })"
        >
          <span>视觉 NG 任务率</span><strong>{{ ngRate }}</strong>
        </button>
      </div>
      <section class="card section-heading">
        <div class="section-toolbar">
          <div>
            <h2>视觉检测 NG 趋势</h2>
            <p class="muted">NG任务数 / 全部视觉检测任务；REVIEW单独计数</p>
          </div>
          <el-button v-if="can('vision.read')" link type="primary" @click="drill('vision')"
            >检测明细</el-button
          >
        </div>
        <ChartPanel
          :option="ngOption"
          :empty="!summary?.visionNgTrend?.length"
          @select="can('vision.read') && drill('vision')"
        />
      </section>
      <section v-if="can('production.read')" class="card table-card section-heading">
        <div class="section-toolbar">
          <h2>生产工单进度</h2>
          <el-button link type="primary" @click="drill('work-orders')">全部工单</el-button>
        </div>
        <DataTable
          path="/work-orders"
          :filters="filters"
          :columns="[
            { key: 'workOrderNo', label: '工单号' },
            { key: 'productName', label: '产品' },
            { key: 'planQuantity', label: '计划数量' },
            { key: 'completedQuantity', label: '完成数量' },
            { key: 'goodQuantity', label: '良品数' },
            { key: 'status', label: '状态' },
          ]"
          ><template #status="{ row }"><StatusTag :value="row.status" /></template
          ><template #actions="{ row }"
            ><el-button link type="primary" @click="drill('production', { workOrderId: row.id })"
              >生产记录</el-button
            ></template
          ></DataTable
        >
      </section></template
    ><el-dialog
      :model-value="!!metricDetail"
      :title="metricDetail?.name ?? '指标口径'"
      width="600px"
      @close="metricDetail = undefined"
      ><el-descriptions v-if="metricDetail" :column="1" border
        ><el-descriptions-item label="口径">{{ metricDetail.formula }}</el-descriptions-item
        ><el-descriptions-item label="数值">{{ percent(metricDetail) }}</el-descriptions-item
        ><el-descriptions-item label="分子">{{ metricDetail.numerator }}</el-descriptions-item
        ><el-descriptions-item label="分母">{{ metricDetail.denominator }}</el-descriptions-item
        ><el-descriptions-item label="单位">{{ metricDetail.unit }}</el-descriptions-item
        ><el-descriptions-item v-if="metricDetail.missingReason" label="数据说明">{{
          metricDetail.missingReason
        }}</el-descriptions-item></el-descriptions
      ></el-dialog
    >
  </section>
</template>
