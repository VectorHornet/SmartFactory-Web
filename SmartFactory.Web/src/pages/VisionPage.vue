<script setup lang="ts">
import {
  ElTag,
  ElTabs,
  ElTabPane,
  ElInput,
  ElSelect,
  ElOption,
  ElDatePicker,
  ElButton,
  ElDialog,
  ElFormItem,
  ElDrawer,
  ElDescriptions,
  ElDescriptionsItem,
  ElAlert,
  ElTable,
  ElTableColumn,
  ElEmpty,
  ElCard,
  ElForm,
  ElInputNumber,
  ElSwitch,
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
  put,
  showError,
  type Row,
} from '../api/client'
import { navigate, pageContext } from '../composables/navigation'
const tab = ref('inspections'),
  table = ref<InstanceType<typeof DataTable>>(),
  organizations = ref<Row[]>([]),
  products = ref<Row[]>([]),
  processes = ref<Row[]>([]),
  stations = ref<Row[]>([]),
  defects = ref<Row[]>([]),
  dialog = ref(false),
  editing = ref<Row>(),
  detail = ref<Row>(),
  recipe = ref<Row>(),
  versions = ref<Row[]>([]),
  versionDialog = ref(false),
  versionEditing = ref<Row>(),
  parameters = ref<Row>({}),
  saving = ref(false),
  status = ref(String(pageContext.value.status ?? '')),
  trackingCode = ref(String(pageContext.value.trackingCode ?? '')),
  stationId = ref(String(pageContext.value.stationId ?? '')),
  defectCode = ref(String(pageContext.value.defectCode ?? '')),
  period = ref<string[]>(
    pageContext.value.from && pageContext.value.to
      ? [String(pageContext.value.from), String(pageContext.value.to)]
      : [],
  ),
  cameraSourceDirectory = ref('')
const options = (rows: Row[]) => rows.map((x) => ({ label: optionLabel(x), value: x.id }))
const stationOptions = computed(() =>
  stations.value.map((x) => ({
    label: `${x.stationCode ?? organizations.value.find((o) => o.id === x.stationId)?.code ?? ''} · ${products.value.find((p) => p.id === x.productId)?.name ?? ''}`,
    value: x.id,
  })),
)
const filters = computed(() => ({
  ...pageContext.value,
  status: status.value,
  trackingCode: trackingCode.value,
  stationId: stationId.value,
  defectCode: defectCode.value,
  from: period.value?.[0],
  to: period.value?.[1],
}))
const columns = computed(() =>
  tab.value === 'inspections'
    ? [
        { key: 'capturedAt', label: '采集时间', format: (row: Row) => formatDate(row.capturedAt) },
        { key: 'trackingCode', label: 'SN / 批次', minWidth: 150 },
        { key: 'workOrderNo', label: '工单', minWidth: 170 },
        { key: 'stationCode', label: '工位' },
        { key: 'status', label: '结果' },
        { key: 'recipeCode', label: '配方' },
        { key: 'recipeVersion', label: '版本' },
        { key: 'processingTimeMs', label: '耗时（ms）' },
        { key: 'reviewStatus', label: '复核状态' },
      ]
    : tab.value === 'stations'
      ? [
          {
            key: 'stationCode',
            label: '生产工位',
            format: (row: Row) =>
              organizations.value.find((x) => x.id === row.stationId)?.name ??
              row.stationCode ??
              '—',
          },
          {
            key: 'productId',
            label: '产品',
            format: (row: Row) => products.value.find((x) => x.id === row.productId)?.name ?? '—',
          },
          {
            key: 'processId',
            label: '绑定工序',
            format: (row: Row) => processes.value.find((x) => x.id === row.processId)?.name ?? '—',
          },
          {
            key: 'isEnabled',
            label: '状态',
            format: (row: Row) => (row.isEnabled ? '启用' : '停用'),
          },
        ]
      : tab.value === 'cameras'
        ? [
            { key: 'code', label: '来源编码' },
            { key: 'name', label: '名称' },
            {
              key: 'providerType',
              label: '来源模式',
              format: (row: Row) => (row.providerType === 'FileReplay' ? '文件回放' : '模拟相机'),
            },
            {
              key: 'visionStationId',
              label: '视觉工位',
              format: (row: Row) =>
                stationOptions.value.find((x) => x.value === row.visionStationId)?.label ?? '—',
            },
            {
              key: 'isEnabled',
              label: '状态',
              format: (row: Row) => (row.isEnabled ? '启用' : '停用'),
            },
          ]
        : [
            { key: 'code', label: '配方编码' },
            { key: 'name', label: '名称' },
            {
              key: 'productId',
              label: '产品',
              format: (row: Row) => products.value.find((x) => x.id === row.productId)?.name ?? '—',
            },
            {
              key: 'visionStationId',
              label: '视觉工位',
              format: (row: Row) =>
                stationOptions.value.find((x) => x.value === row.visionStationId)?.label ?? '—',
            },
            {
              key: 'isEnabled',
              label: '状态',
              format: (row: Row) => (row.isEnabled ? '启用' : '停用'),
            },
          ],
)
const fields = computed<Field[]>(() =>
  tab.value === 'stations'
    ? [
        {
          key: 'stationId',
          label: '生产工位',
          type: 'select',
          required: true,
          options: options(organizations.value.filter((x) => x.kind === 'Station' && x.isEnabled)),
        },
        {
          key: 'productId',
          label: '产品',
          type: 'select',
          required: true,
          options: options(products.value.filter((x) => x.isEnabled)),
        },
        {
          key: 'processId',
          label: '视觉工序',
          type: 'select',
          required: true,
          options: options(processes.value.filter((x) => x.isEnabled && x.requiresVision)),
        },
        { key: 'isEnabled', label: '启用状态', type: 'switch' },
      ]
    : tab.value === 'cameras'
      ? [
          { key: 'code', label: '相机来源编码', required: true, disabled: !!editing.value },
          { key: 'name', label: '名称', required: true },
          {
            key: 'visionStationId',
            label: '视觉工位',
            type: 'select',
            required: true,
            options: stationOptions.value,
          },
          {
            key: 'providerType',
            label: '来源模式',
            type: 'select',
            required: true,
            options: [
              { label: '文件回放', value: 'FileReplay' },
              { label: '模拟相机', value: 'Simulated' },
            ],
          },
          { key: 'isEnabled', label: '启用状态', type: 'switch' },
        ]
      : [
          { key: 'code', label: '配方编码', required: true, disabled: !!editing.value },
          { key: 'name', label: '配方名称', required: true },
          {
            key: 'productId',
            label: '产品',
            type: 'select',
            required: true,
            options: options(products.value.filter((x) => x.isEnabled)),
          },
          {
            key: 'visionStationId',
            label: '视觉工位',
            type: 'select',
            required: true,
            options: stationOptions.value,
          },
          { key: 'isEnabled', label: '启用状态', type: 'switch' },
        ],
)
async function loadOptions() {
  try {
    ;[organizations.value, products.value, processes.value, stations.value, defects.value] =
      await Promise.all([
        all('/organizations'),
        all('/products'),
        all('/processes'),
        all('/vision/stations'),
        all('/defects'),
      ])
  } catch (error) {
    showError(error)
  }
}
function edit(row?: Row) {
  editing.value = row ? { ...row } : undefined
  cameraSourceDirectory.value = ''
  try {
    const config = JSON.parse(row?.configurationJson ?? '{}')
    cameraSourceDirectory.value = config.directory ?? ''
  } catch {
    /* enter valid camera source configuration */
  }
  dialog.value = true
}
async function save(values: Row) {
  if (tab.value === 'cameras')
    values.configurationJson = JSON.stringify(
      values.providerType === 'FileReplay' ? {} : { directory: cameraSourceDirectory.value },
    )
  await (editing.value
    ? put(`/vision/${tab.value}/${editing.value.id}`, values)
    : post(`/vision/${tab.value}`, values))
  await loadOptions()
  ElMessage.success('已保存')
}
async function showDetail(row: Row) {
  try {
    detail.value = await get(`/vision/inspections/${row.id}`)
  } catch (error) {
    showError(error)
  }
}
async function showVersions(row: Row) {
  recipe.value = row
  try {
    const result = await get<Row[] | { items: Row[] }>(`/vision/recipes/${row.id}/versions`)
    versions.value = Array.isArray(result) ? result : result.items
  } catch (error) {
    showError(error)
  }
}
function addRoi() {
  parameters.value.rois.push({
    code: `ROI-${String(parameters.value.rois.length + 1).padStart(2, '0')}`,
    x: 0,
    y: 0,
    width: 100,
    height: 100,
    minimumArea: 100,
    maximumArea: 10000,
    defectCode: defects.value.find((x) => x.isEnabled)?.code ?? '',
    minimumWidth: 0,
    maximumWidth: 100000,
    minimumHeight: 0,
    maximumHeight: 100000,
    minimumCircularity: 0,
    maximumCircularity: 1,
  })
}
function editVersion(row?: Row, clone = false) {
  versionEditing.value = clone ? undefined : row
  parameters.value = row
    ? structuredClone(row.parameters)
    : {
        imageWidth: 640,
        imageHeight: 480,
        threshold: 127,
        invert: true,
        blurSize: 3,
        morphologySize: 3,
        thresholdMode: 'Fixed',
        filter: 'Gaussian',
        morphology: 'Open',
        rois: [],
      }
  if (!row) addRoi()
  versionDialog.value = true
}
async function saveVersion() {
  const p = parameters.value
  if (!p.rois.length) {
    ElMessage.warning('至少配置一个矩形ROI。')
    return
  }
  for (const roi of p.rois)
    if (
      !roi.code ||
      !roi.defectCode ||
      roi.x < 0 ||
      roi.y < 0 ||
      roi.width < 1 ||
      roi.height < 1 ||
      roi.x + roi.width > p.imageWidth ||
      roi.y + roi.height > p.imageHeight ||
      roi.minimumArea > roi.maximumArea
    ) {
      ElMessage.warning('请检查ROI编码、缺陷码、基准图像边界及面积上下限。')
      return
    }
  saving.value = true
  try {
    await (versionEditing.value
      ? put(`/vision/recipes/${recipe.value!.id}/versions/${versionEditing.value.number}`, {
          parameters: p,
          version: versionEditing.value.version,
        })
      : post(`/vision/recipes/${recipe.value!.id}/versions`, { parameters: p }))
    versionDialog.value = false
    await showVersions(recipe.value!)
    ElMessage.success('配方草稿已保存')
  } catch (error) {
    showError(error)
  } finally {
    saving.value = false
  }
}
async function publish(row: Row) {
  try {
    await ElMessageBox.confirm(
      `发布 ${recipe.value?.code} v${row.number}？发布后的参数不可覆盖，历史检测保留该版本快照。`,
      '发布配方',
      { type: 'warning' },
    )
    await post(`/vision/recipes/${recipe.value!.id}/versions/${row.number}/publish`, {
      version: row.version,
    })
    await showVersions(recipe.value!)
    ElMessage.success('配方已发布')
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  }
}
function parsed(value: unknown): Row[] {
  try {
    const result = typeof value === 'string' ? JSON.parse(value) : value
    return Array.isArray(result) ? result : []
  } catch {
    return []
  }
}
onMounted(() => {
  void loadOptions()
  if (pageContext.value.inspectionId) void showDetail({ id: pageContext.value.inspectionId })
})
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>视觉检测</h1>
        <p>图片回放与 OpenCV 规则检测由 WPF 工作站执行，Web 管理配方并回看质量证据。</p>
      </div>
      <el-tag type="info" effect="plain">首版模式：文件回放 / 模拟相机</el-tag>
    </div>
    <el-tabs v-model="tab"
      ><el-tab-pane label="检测历史" name="inspections" /><el-tab-pane
        label="检测配方"
        name="recipes" /><el-tab-pane label="视觉工位" name="stations" /><el-tab-pane
        label="相机来源"
        name="cameras"
    /></el-tabs>
    <div class="card table-card">
      <div v-if="tab === 'inspections'" class="filter-row multi-filter">
        <el-input v-model="trackingCode" placeholder="SN / 批次号" clearable /><el-select
          v-model="status"
          clearable
          placeholder="全部检测结果"
          ><el-option label="OK · 合格" value="OK" /><el-option
            label="NG · 不合格"
            value="NG" /><el-option label="REVIEW · 待复核" value="REVIEW" /></el-select
        ><el-select v-model="stationId" filterable clearable placeholder="全部工位"
          ><el-option
            v-for="row in organizations.filter((x) => x.kind === 'Station')"
            :key="row.id"
            :label="optionLabel(row)"
            :value="row.id" /></el-select
        ><el-select v-model="defectCode" filterable clearable placeholder="全部缺陷"
          ><el-option
            v-for="row in defects"
            :key="row.id"
            :label="optionLabel(row)"
            :value="row.code" /></el-select
        ><el-date-picker
          v-model="period"
          type="datetimerange"
          value-format="YYYY-MM-DDTHH:mm:ssZ"
          range-separator="至"
          start-placeholder="开始时间"
          end-placeholder="结束时间"
        />
      </div>
      <DataTable
        ref="table"
        :path="`/vision/${tab}`"
        :columns="columns"
        :filters="tab === 'inspections' ? filters : undefined"
        ><template #toolbar
          ><el-button
            v-if="tab !== 'inspections' && can('vision.manage')"
            type="primary"
            @click="edit()"
            >新增{{
              ({ recipes: '配方', stations: '视觉工位', cameras: '相机来源' } as Row)[tab]
            }}</el-button
          ></template
        ><template #status="{ row }"><StatusTag :value="row.status" /></template
        ><template #reviewStatus="{ row }"><StatusTag :value="row.reviewStatus" /></template
        ><template #actions="{ row }"
          ><template v-if="tab === 'inspections'"
            ><el-button link type="primary" @click="showDetail(row)">图像 / 详情</el-button
            ><el-button
              v-if="can('trace.read')"
              link
              type="primary"
              @click="navigate('trace', { trackingCode: row.trackingCode })"
              >追溯</el-button
            ><el-button
              v-if="can('quality.read') && row.status !== 'OK'"
              link
              type="warning"
              @click="navigate('quality', { trackingCode: row.trackingCode })"
              >质量复核</el-button
            ></template
          ><template v-else
            ><el-button v-if="tab === 'recipes'" link type="primary" @click="showVersions(row)"
              >配方版本</el-button
            ><el-button v-if="can('vision.manage')" link type="primary" @click="edit(row)"
              >编辑</el-button
            ></template
          ></template
        ></DataTable
      >
    </div>
    <el-dialog
      v-model="dialog"
      :title="`${editing ? '编辑' : '新增'}${({ recipes: '配方', stations: '视觉工位', cameras: '相机来源' } as Row)[tab]}`"
      width="600px"
      destroy-on-close
      ><RecordForm
        :fields="fields"
        :initial="editing"
        :submit="save"
        @cancel="dialog = false"
        @saved="
          () => {
            dialog = false
            table?.reload()
          }
        "
        ><template v-if="tab === 'cameras'" #default="{ values }"
          ><el-form-item v-if="values.providerType === 'Simulated'" label="模拟相机样例目录"
            ><el-input v-model="cameraSourceDirectory" placeholder="填写工作站本地样例图片目录" />
            <div class="field-hint">
              目录由 WPF 工作站本机读取，图片不在 Web 端采集。
            </div></el-form-item
          >
          <p v-else class="muted">文件回放在 WPF 工作站通过文件对话框选择本地图片。</p></template
        ></RecordForm
      ></el-dialog
    >
    <el-drawer
      :model-value="!!detail"
      title="视觉检测详情与图像证据"
      size="min(1120px,94vw)"
      @close="detail = undefined"
      ><template v-if="detail"
        ><div class="inspection-header">
          <div>
            <strong>{{ detail.trackingCode }}</strong>
            <p>
              {{ detail.workOrderNo }} · {{ detail.stationCode }} ·
              {{ formatDate(detail.capturedAt) }}
            </p>
          </div>
          <StatusTag :value="detail.status" />
        </div>
        <ImageEvidence
          :raw-id="detail.rawImageId"
          :annotated-id="detail.annotatedImageId"
          :raw-missing="detail.rawImageMissing"
          :annotated-missing="detail.annotatedImageMissing" /><el-descriptions
          :column="3"
          border
          class="section-heading"
          ><el-descriptions-item label="配方版本"
            >{{ detail.recipeCode }} v{{ detail.recipeVersion }}</el-descriptions-item
          ><el-descriptions-item label="检测耗时"
            >{{ detail.processingTimeMs }} ms</el-descriptions-item
          ><el-descriptions-item label="引擎"
            >{{ detail.engine }} {{ detail.engineVersion }}</el-descriptions-item
          ><el-descriptions-item label="设备">{{ detail.deviceCode }}</el-descriptions-item
          ><el-descriptions-item label="相机">{{ detail.cameraCode }}</el-descriptions-item
          ><el-descriptions-item label="复核状态"
            ><StatusTag :value="detail.reviewStatus" /></el-descriptions-item></el-descriptions
        ><el-alert
          v-if="detail.errorCode"
          :title="`检测异常：${detail.errorCode}`"
          type="warning"
          show-icon />
        <h3 class="section-heading">缺陷与测量</h3>
        <el-table :data="parsed(detail.defectsJson)" border empty-text="无缺陷记录"
          ><el-table-column prop="defectCode" label="缺陷码" /><el-table-column
            prop="roiCode"
            label="ROI" /><el-table-column prop="areaPx" label="面积 px²" /></el-table
        ><el-table :data="parsed(detail.measurementsJson)" border empty-text="无测量记录"
          ><el-table-column prop="name" label="测量项" /><el-table-column
            prop="value"
            label="数值" /><el-table-column prop="unit" label="单位" /></el-table></template
    ></el-drawer>
    <el-drawer
      :model-value="!!recipe"
      :title="`${recipe?.code ?? ''} · 配方版本`"
      size="760px"
      @close="recipe = undefined"
      ><el-button v-if="can('vision.manage')" type="primary" @click="editVersion()"
        >新建配方版本</el-button
      ><el-empty v-if="!versions.length" description="尚无配方版本" /><el-card
        v-for="version in versions"
        :key="version.id"
        class="version-card"
        ><template #header
          ><div class="section-toolbar">
            <strong>v{{ version.number }}</strong
            ><StatusTag :value="version.status" />
            <div v-if="can('vision.manage')">
              <el-button
                v-if="version.status === 'Draft'"
                link
                type="primary"
                @click="editVersion(version)"
                >编辑草稿</el-button
              ><el-button
                v-if="version.status === 'Draft'"
                link
                type="primary"
                @click="publish(version)"
                >发布</el-button
              ><el-button link type="primary" @click="editVersion(version, true)"
                >复制为新版本</el-button
              >
            </div>
          </div></template
        >
        <p class="muted">
          基准 {{ version.parameters.imageWidth }} × {{ version.parameters.imageHeight }} px ·
          {{ version.parameters.thresholdMode }} 阈值 {{ version.parameters.threshold }} ·
          {{ version.parameters.filter }} · {{ version.parameters.morphology }}
        </p>
        <el-table :data="version.parameters.rois" border
          ><el-table-column prop="code" label="ROI" /><el-table-column label="矩形像素坐标"
            ><template #default="{ row }"
              >({{ row.x }}, {{ row.y }}) {{ row.width }}×{{ row.height }}</template
            ></el-table-column
          ><el-table-column label="面积区间"
            ><template #default="{ row }"
              >{{ row.minimumArea }}–{{ row.maximumArea }} px²</template
            ></el-table-column
          ><el-table-column prop="defectCode" label="缺陷码" /></el-table></el-card
    ></el-drawer>
    <el-dialog
      v-model="versionDialog"
      :title="versionEditing ? '编辑配方草稿' : '新配方版本'"
      width="min(1150px,95vw)"
      destroy-on-close
      ><el-alert
        title="ROI 使用原图像素坐标；输入图像尺寸与基准不符时须重新校准，检测不得输出 OK。"
        type="info"
        :closable="false"
      /><el-form label-position="top" class="recipe-parameters"
        ><el-form-item label="基准图像宽度（px）"
          ><el-input-number v-model="parameters.imageWidth" :min="1" :max="10000" /></el-form-item
        ><el-form-item label="基准图像高度（px）"
          ><el-input-number v-model="parameters.imageHeight" :min="1" :max="10000" /></el-form-item
        ><el-form-item label="阈值模式"
          ><el-select v-model="parameters.thresholdMode"
            ><el-option label="固定阈值" value="Fixed" /><el-option
              label="自适应阈值"
              value="Adaptive" /></el-select></el-form-item
        ><el-form-item label="固定阈值"
          ><el-input-number v-model="parameters.threshold" :min="0" :max="255" /></el-form-item
        ><el-form-item label="降噪滤波"
          ><el-select v-model="parameters.filter"
            ><el-option label="高斯滤波" value="Gaussian" /><el-option
              label="中值滤波"
              value="Median" /></el-select></el-form-item
        ><el-form-item label="滤波核（奇数）"
          ><el-input-number
            v-model="parameters.blurSize"
            :min="1"
            :max="31"
            :step="2"
            step-strictly /></el-form-item
        ><el-form-item label="形态学操作"
          ><el-select v-model="parameters.morphology"
            ><el-option
              v-for="value in ['None', 'Open', 'Close', 'Erode', 'Dilate']"
              :key="value"
              :label="
                (
                  {
                    None: '不处理',
                    Open: '开运算',
                    Close: '闭运算',
                    Erode: '腐蚀',
                    Dilate: '膨胀',
                  } as Row
                )[value]
              "
              :value="value" /></el-select></el-form-item
        ><el-form-item label="形态学核（奇数）"
          ><el-input-number
            v-model="parameters.morphologySize"
            :min="1"
            :max="31"
            :step="2"
            step-strictly /></el-form-item
        ><el-form-item label="反向二值化"><el-switch v-model="parameters.invert" /></el-form-item
      ></el-form>
      <div class="section-toolbar">
        <h3>矩形 ROI 与判定规则</h3>
        <el-button @click="addRoi">添加ROI</el-button>
      </div>
      <div v-for="(roi, index) in parameters.rois" :key="index" class="roi-editor">
        <div class="roi-header">
          <el-input v-model="roi.code" placeholder="ROI编码" /><el-select
            v-model="roi.defectCode"
            filterable
            placeholder="缺陷码"
            ><el-option
              v-for="defect in defects.filter((x) => x.isEnabled)"
              :key="defect.id"
              :label="optionLabel(defect)"
              :value="defect.code" /></el-select
          ><el-button link type="danger" @click="parameters.rois.splice(index, 1)"
            >移除ROI</el-button
          >
        </div>
        <div class="roi-fields">
          <label
            v-for="field in [
              { key: 'x', text: 'X' },
              { key: 'y', text: 'Y' },
              { key: 'width', text: '矩形宽度' },
              { key: 'height', text: '矩形高度' },
              { key: 'minimumArea', text: '最小面积 px²' },
              { key: 'maximumArea', text: '最大面积 px²' },
              { key: 'minimumWidth', text: '最小轮廓宽度' },
              { key: 'maximumWidth', text: '最大轮廓宽度' },
              { key: 'minimumHeight', text: '最小轮廓高度' },
              { key: 'maximumHeight', text: '最大轮廓高度' },
              { key: 'minimumCircularity', text: '最小圆度 0–1' },
              { key: 'maximumCircularity', text: '最大圆度 0–1' },
            ]"
            :key="field.key"
            ><span>{{ field.text }}</span
            ><el-input-number v-model="roi[field.key]" :min="0" controls-position="right"
          /></label>
        </div>
      </div>
      <template #footer
        ><el-button @click="versionDialog = false">取消</el-button
        ><el-button type="primary" :loading="saving" @click="saveVersion"
          >保存草稿</el-button
        ></template
      ></el-dialog
    >
  </section>
</template>
