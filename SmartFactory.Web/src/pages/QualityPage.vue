<script setup lang="ts">
import {
  ElButton,
  ElInput,
  ElSelect,
  ElOption,
  ElDatePicker,
  ElDialog,
  ElFormItem,
  ElDrawer,
  ElDescriptions,
  ElDescriptionsItem,
  ElTimeline,
  ElTimelineItem,
  ElEmpty,
  ElTable,
  ElTableColumn,
} from 'element-plus'
import { computed, onMounted, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import StatusTag from '../components/StatusTag.vue'
import ImageEvidence from '../components/ImageEvidence.vue'
import type { Field } from '../components/RecordForm.vue'
import {
  all,
  can,
  formatDate,
  get,
  optionLabel,
  post,
  request,
  showError,
  type Row,
} from '../api/client'
import { navigate, pageContext } from '../composables/navigation'
const table = ref<InstanceType<typeof DataTable>>(),
  operations = ref<Row[]>([]),
  defects = ref<Row[]>([]),
  manualDialog = ref(false),
  dispositionDialog = ref(false),
  selected = ref<Row>(),
  history = ref<Row>(),
  dispositions = ref<Row[]>([]),
  trackingCode = ref(String(pageContext.value.trackingCode ?? '')),
  result = ref(String(pageContext.value.status ?? '')),
  reviewStatus = ref(''),
  period = ref<string[]>(
    pageContext.value.from && pageContext.value.to
      ? [String(pageContext.value.from), String(pageContext.value.to)]
      : [],
  ),
  image = ref<Row>(),
  uploading = ref(false)
const filters = computed(() => ({
  ...pageContext.value,
  trackingCode: trackingCode.value,
  status: result.value,
  reviewStatus: reviewStatus.value,
  from: period.value?.[0],
  to: period.value?.[1],
}))
const columns = [
  { key: 'inspectedAt', label: '检验时间', format: (row: Row) => formatDate(row.inspectedAt) },
  { key: 'workOrderNo', label: '工单', minWidth: 170 },
  { key: 'trackingCode', label: 'SN / 批次', minWidth: 150 },
  { key: 'result', label: '检验结果' },
  { key: 'reviewStatus', label: '处置状态' },
  {
    key: 'defectCodesJson',
    label: '缺陷代码',
    format: (row: Row) => codes(row.defectCodesJson).join('、'),
  },
  { key: 'note', label: '说明', minWidth: 170 },
]
const manualFields = computed<Field[]>(() => [
  {
    key: 'operationId',
    label: '工序履历',
    type: 'select',
    required: true,
    options: operations.value
      .filter((row) => ['Active', 'Quarantined'].includes(row.status))
      .map((row) => ({
        label: `${row.trackingCode} · ${row.workOrderNo} · ${row.stationCode} · 工序${row.sequence}`,
        value: row.id,
      })),
  },
  {
    key: 'status',
    label: '检验结果',
    type: 'select',
    required: true,
    options: [
      { label: 'OK · 合格', value: 'OK' },
      { label: 'NG · 不合格', value: 'NG' },
      { label: 'REVIEW · 待复核', value: 'REVIEW' },
    ],
  },
  {
    key: 'defectCodes',
    label: '缺陷代码',
    type: 'multi',
    options: defects.value
      .filter((x) => x.isEnabled)
      .map((x) => ({ label: optionLabel(x), value: x.code })),
  },
  {
    key: 'location',
    label: '缺陷位置',
    hint: '填写工件部位或检测区域；保存时与缺陷名称、等级共同形成历史快照。',
  },
  { key: 'note', label: '检验说明', type: 'textarea', required: true },
])
const dispositionFields = computed<Field[]>(() => [
  {
    key: 'disposition',
    label: '复核结论',
    type: 'select',
    required: true,
    options: [
      { label: '确认不良', value: 'ConfirmNG' },
      { label: '返工', value: 'Rework' },
      { label: '报废', value: 'Scrap' },
      ...(can('quality.release')
        ? [
            { label: '误报（需放行权限）', value: 'FalsePositive' },
            { label: '授权放行', value: 'Release' },
          ]
        : []),
    ],
  },
  {
    key: 'reason',
    label: '复核原因',
    type: 'textarea',
    required: true,
    hint: '复核人和时间由系统记录；处置追加到历史并写入审计。',
  },
])
function codes(value: unknown): any[] {
  try {
    const parsed = typeof value === 'string' ? JSON.parse(value) : value
    return Array.isArray(parsed) ? parsed : []
  } catch {
    return []
  }
}
async function loadOptions() {
  try {
    const [wip, dictionary] = await Promise.all([all('/wip'), all('/defects')])
    operations.value = wip
    defects.value = dictionary
  } catch (error) {
    showError(error)
  }
}
async function saveManual(values: Row) {
  if (values.status === 'NG' && !values.defectCodes?.length)
    throw new Error('不合格检验至少选择一个缺陷码。')
  if (values.status === 'OK' && values.defectCodes?.length)
    throw new Error('合格检验不能包含缺陷码。')
  await post('/qms/inspections', { ...values, imageId: image.value?.id ?? null })
  image.value = undefined
  ElMessage.success('检验记录已保存')
}
async function upload(event: Event) {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  if (!file) return
  uploading.value = true
  try {
    if (file.type !== 'image/png' || file.size > 12 * 1024 * 1024)
      throw new Error('请上传不超过12MiB的PNG图像。')
    const body = new FormData()
    body.append('file', file)
    image.value = await request('/vision/images', { method: 'POST', body })
    ElMessage.success('图像已上传')
  } catch (error) {
    showError(error)
  } finally {
    input.value = ''
    uploading.value = false
  }
}
async function dispose(values: Row) {
  await ElMessageBox.confirm(
    `确认对 ${selected.value?.trackingCode} 执行${dispositionFields.value[0]!.options?.find((x) => x.value === values.disposition)?.label}？该处置将保留历史记录。`,
    '确认质量处置',
    { type: 'warning' },
  )
  await post(`/qms/inspections/${selected.value!.id}/disposition`, {
    ...values,
    version: selected.value!.version,
  })
  ElMessage.success('复核处置已保存')
}
async function showHistory(row: Row) {
  history.value = row
  try {
    const data = await get<Row[] | { items: Row[] }>(`/qms/inspections/${row.id}/dispositions`)
    dispositions.value = Array.isArray(data) ? data : data.items
  } catch (error) {
    showError(error)
  }
}
onMounted(loadOptions)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>质量管理</h1>
        <p>汇总视觉与人工检验，保留缺陷、复核及返工处置全过程。</p>
      </div>
      <el-button
        v-if="can('quality.review')"
        type="primary"
        @click="
          () => {
            loadOptions()
            image = undefined
            manualDialog = true
          }
        "
        >人工检验</el-button
      >
    </div>
    <div class="card table-card">
      <div class="filter-row multi-filter">
        <el-input v-model="trackingCode" clearable placeholder="SN / 批次号" /><el-select
          v-model="result"
          clearable
          placeholder="全部检验结果"
          ><el-option label="合格 OK" value="OK" /><el-option
            label="不合格 NG"
            value="NG" /><el-option label="待复核 REVIEW" value="REVIEW" /></el-select
        ><el-select v-model="reviewStatus" clearable placeholder="全部处置状态"
          ><el-option
            v-for="item in [
              { label: '待复核', value: 'Pending' },
              { label: '返工', value: 'Rework' },
              { label: '报废', value: 'Scrap' },
              { label: '放行', value: 'Release' },
              { label: '确认不良', value: 'ConfirmNG' },
              { label: '误报', value: 'FalsePositive' },
            ]"
            :key="item.value"
            :label="item.label"
            :value="item.value" /></el-select
        ><el-date-picker
          v-model="period"
          type="datetimerange"
          value-format="YYYY-MM-DDTHH:mm:ssZ"
          start-placeholder="开始时间"
          end-placeholder="结束时间"
          range-separator="至"
        />
      </div>
      <DataTable ref="table" path="/qms/inspections" :columns="columns" :filters="filters"
        ><template #result="{ row }"><StatusTag :value="row.result" /></template
        ><template #reviewStatus="{ row }"><StatusTag :value="row.reviewStatus" /></template
        ><template #actions="{ row }"
          ><el-button
            v-if="can('quality.review') && ['Pending', 'ConfirmNG'].includes(row.reviewStatus)"
            link
            type="warning"
            @click="
              () => {
                selected = row
                dispositionDialog = true
              }
            "
            >复核处置</el-button
          ><el-button link type="primary" @click="showHistory(row)">处置历史</el-button
          ><el-button
            v-if="row.visionInspectionId"
            link
            type="primary"
            @click="
              () => {
                navigate('vision', {
                  inspectionId: row.visionInspectionId,
                  trackingCode: row.trackingCode,
                })
              }
            "
            >图像证据</el-button
          ><el-button
            link
            type="primary"
            @click="navigate('trace', { trackingCode: row.trackingCode })"
            >追溯</el-button
          ></template
        ></DataTable
      >
    </div>
    <el-dialog v-model="manualDialog" title="人工检验记录" width="620px" destroy-on-close
      ><RecordForm
        :fields="manualFields"
        :submit="saveManual"
        @cancel="manualDialog = false"
        @saved="
          () => {
            manualDialog = false
            table?.reload()
          }
        "
        ><el-form-item label="缺陷图像（可选，PNG）"
          ><label class="file-button"
            >{{ uploading ? '正在上传' : image ? '重新上传' : '选择图像'
            }}<input type="file" accept="image/png" :disabled="uploading" @change="upload" /></label
          ><span v-if="image" class="muted"
            >{{ image.width }}×{{ image.height }} px · SHA256
            {{ String(image.sha256).slice(0, 12) }}…</span
          ></el-form-item
        ></RecordForm
      ></el-dialog
    ><el-dialog
      v-model="dispositionDialog"
      :title="`质量复核 · ${selected?.trackingCode}`"
      width="600px"
      destroy-on-close
      ><RecordForm
        :fields="dispositionFields"
        :submit="dispose"
        @cancel="dispositionDialog = false"
        @saved="
          () => {
            dispositionDialog = false
            table?.reload()
          }
        " /></el-dialog
    ><el-drawer
      :model-value="!!history"
      title="质量处置历史"
      size="760px"
      @close="history = undefined"
      ><el-descriptions v-if="history" :column="2" border
        ><el-descriptions-item label="SN / 批次">{{ history.trackingCode }}</el-descriptions-item
        ><el-descriptions-item label="工单">{{ history.workOrderNo }}</el-descriptions-item
        ><el-descriptions-item label="初始结果"
          ><StatusTag :value="history.result" /></el-descriptions-item
        ><el-descriptions-item label="当前处置"
          ><StatusTag :value="history.reviewStatus" /></el-descriptions-item
        ><el-descriptions-item label="缺陷">{{
          codes(history.defectCodesJson).join('、') || '无'
        }}</el-descriptions-item
        ><el-descriptions-item label="说明">{{
          history.note
        }}</el-descriptions-item></el-descriptions
      >
      <h3 class="section-heading">缺陷明细快照</h3>
      <el-table :data="codes(history?.defectDetailsJson)" border empty-text="无缺陷明细"
        ><el-table-column prop="code" label="缺陷码" /><el-table-column
          prop="name"
          label="名称" /><el-table-column prop="severity" label="等级" /><el-table-column
          prop="location"
          label="位置" /><el-table-column prop="description" label="说明" /></el-table
      ><ImageEvidence
        v-if="history?.imageId"
        :raw-id="history.imageId"
        :annotated-id="history.imageId" />
      <h3 class="section-heading">追加处置记录</h3>
      <el-timeline v-if="dispositions.length"
        ><el-timeline-item
          v-for="row in dispositions"
          :key="row.id"
          :timestamp="formatDate(row.reviewedAt)"
          ><StatusTag :value="row.disposition" />
          <p>{{ row.reason }}</p>
          <small>{{ row.reviewerName }} · 原状态 {{ row.previousStatus }}</small></el-timeline-item
        ></el-timeline
      ><el-empty v-else description="尚无人工复核处置"
    /></el-drawer>
  </section>
</template>
