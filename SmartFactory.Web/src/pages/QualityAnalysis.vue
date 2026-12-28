<script setup lang="ts">
import { ElSelect, ElOption, ElDatePicker, ElButton } from 'element-plus'
import { computed, onMounted, ref, watch } from 'vue'
import { ElMessage } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import ChartPanel from '../components/ChartPanel.vue'
import StatusTag from '../components/StatusTag.vue'
import {
  all,
  changed,
  formatDate,
  get,
  optionLabel,
  query,
  showError,
  type Row,
} from '../api/client'
import { navigate, todayRange } from '../composables/navigation'
const groupBy = ref('defect'),
  groups = ref<Row[]>([]),
  products = ref<Row[]>([]),
  devices = ref<Row[]>([]),
  workOrders = ref<Row[]>([]),
  recipeVersions = ref<Row[]>([]),
  defects = ref<Row[]>([]),
  period = ref<string[]>(todayRange()),
  filterKey = ref('')
const keyName: Record<string, string> = {
  product: 'productId',
  workOrder: 'workOrderId',
  device: 'deviceId',
  recipe: 'recipeVersionId',
  defect: 'defectCode',
}
const filters = computed(() => ({
  groupBy: groupBy.value,
  from: period.value?.[0],
  to: period.value?.[1],
  [keyName[groupBy.value]!]: filterKey.value,
}))
const options = computed(() =>
  groupBy.value === 'product'
    ? products.value
    : groupBy.value === 'workOrder'
      ? workOrders.value
      : groupBy.value === 'device'
        ? devices.value
        : groupBy.value === 'recipe'
          ? recipeVersions.value
          : defects.value,
)
function keyLabel(key: string) {
  const row = options.value.find((x) => (groupBy.value === 'defect' ? x.code : x.id) === key)
  return row ? optionLabel(row) : key
}
const chartOption = computed(() => ({
  color: ['#2879df', '#df5d65', '#e4a13b'],
  tooltip: { trigger: 'axis' },
  legend: { data: ['合格', '不合格', '待复核'] },
  grid: { left: 55, right: 20, top: 40, bottom: 70 },
  xAxis: {
    type: 'category',
    data: groups.value.map((row) => keyLabel(row.key)),
    axisLabel: { rotate: 20, overflow: 'truncate', width: 130 },
  },
  yAxis: { type: 'value', minInterval: 1 },
  series: [
    { name: '合格', type: 'bar', stack: 'quality', data: groups.value.map((row) => row.ok) },
    { name: '不合格', type: 'bar', stack: 'quality', data: groups.value.map((row) => row.ng) },
    { name: '待复核', type: 'bar', stack: 'quality', data: groups.value.map((row) => row.review) },
  ],
}))
async function load() {
  try {
    const result = await get<Row>(`/qms/analysis?${query(filters.value)}`)
    groups.value = result.groups ?? []
  } catch (error) {
    showError(error)
  }
}
async function optionsLoad() {
  try {
    const [optionsResult, dictionaryProducts, dictionaryDefects] = await Promise.all([
      get<Row>('/business/options'),
      all('/products'),
      all('/defects'),
    ])
    products.value = dictionaryProducts
    defects.value = dictionaryDefects
    devices.value = optionsResult.devices ?? []
    workOrders.value = optionsResult.workOrders ?? []
    recipeVersions.value = (optionsResult.recipeVersions ?? []).map((x: Row) => ({
      ...x,
      code: `${x.recipeCode ?? ''} v${x.number}`,
      name: '',
    }))
  } catch (error) {
    showError(error)
  }
}
function selectGroup(params: Record<string, unknown>) {
  const row = groups.value[Number(params.dataIndex)]
  if (row && ['None', 'Unassigned', 'Manual'].includes(row.key)) {
    ElMessage.info('该分组没有对应关联编码，请按工单或产品维度查询明细。')
    return
  }
  if (row) filterKey.value = row.key
}
watch(groupBy, () => (filterKey.value = ''))
watch(() => [filters.value, changed.value], load, { deep: true })
onMounted(() => {
  void optionsLoad()
  void load()
})
</script>
<template>
  <div>
    <div class="filter-row multi-filter">
      <el-select v-model="groupBy"
        ><el-option
          v-for="option in [
            { value: 'defect', label: '按缺陷' },
            { value: 'product', label: '按产品' },
            { value: 'workOrder', label: '按工单' },
            { value: 'device', label: '按设备' },
            { value: 'recipe', label: '按配方版本' },
          ]"
          :key="option.value"
          :label="option.label"
          :value="option.value" /></el-select
      ><el-select v-model="filterKey" clearable filterable placeholder="全部分组 / 点击图表下钻"
        ><el-option
          v-for="row in options"
          :key="row.id"
          :value="groupBy === 'defect' ? row.code : row.id"
          :label="optionLabel(row)" /></el-select
      ><el-date-picker
        v-model="period"
        type="datetimerange"
        value-format="YYYY-MM-DDTHH:mm:ssZ"
        start-placeholder="开始时间"
        end-placeholder="结束时间"
        range-separator="至"
        :clearable="false"
      /><el-button @click="load">刷新</el-button>
    </div>
    <p class="muted">
      按检验任务统计；一个检验可包含多个缺陷，因此按缺陷分组汇总不可直接相加为产品件数。点击柱状图筛选关联明细。
    </p>
    <ChartPanel :option="chartOption" :empty="!groups.length" @select="selectGroup" /><DataTable
      path="/qms/analysis"
      :filters="filters"
      :columns="[
        {
          key: 'inspectedAt',
          label: '检验时间',
          format: (row: Row) => formatDate(row.inspectedAt),
        },
        { key: 'workOrderNo', label: '工单' },
        { key: 'trackingCode', label: 'SN / 批次' },
        { key: 'result', label: '结果' },
        { key: 'reviewStatus', label: '复核状态' },
      ]"
      ><template #result="{ row }"><StatusTag :value="row.result" /></template
      ><template #reviewStatus="{ row }"><StatusTag :value="row.reviewStatus" /></template
      ><template #actions="{ row }"
        ><el-button
          link
          type="primary"
          @click="navigate('trace', { trackingCode: row.trackingCode })"
          >追溯</el-button
        ><el-button
          link
          type="primary"
          @click="navigate('quality', { trackingCode: row.trackingCode })"
          >检验明细</el-button
        ></template
      ></DataTable
    >
  </div>
</template>
