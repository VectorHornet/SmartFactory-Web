<script setup lang="ts">
import {
  ElTabs,
  ElTabPane,
  ElTree,
  ElButton,
  ElDialog,
  ElDrawer,
  ElEmpty,
  ElCard,
  ElTag,
  ElTable,
  ElTableColumn,
  ElSelect,
  ElOption,
  ElInputNumber,
  ElCheckbox,
} from 'element-plus'
import { computed, onMounted, ref, watch } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import type { Field } from '../components/RecordForm.vue'
import { all, can, get, optionLabel, post, put, showError, type Row } from '../api/client'
const section = ref('organizations'),
  table = ref<InstanceType<typeof DataTable>>(),
  dialog = ref(false),
  selected = ref<Row>(),
  organizations = ref<Row[]>([]),
  products = ref<Row[]>([]),
  processes = ref<Row[]>([])
const route = ref<Row>(),
  versions = ref<Row[]>([]),
  versionDialog = ref(false),
  steps = ref<Row[]>([]),
  pending = ref(false)
const labels: Record<string, string> = {
  Factory: '工厂',
  Workshop: '车间',
  Line: '产线',
  Station: '工位',
  SN: '单件SN',
  Batch: '批次',
  Draft: '草稿',
  Published: '已发布',
}
const sections = [
  { id: 'organizations', label: '组织与工位' },
  { id: 'products', label: '产品' },
  { id: 'processes', label: '工序' },
  { id: 'routes', label: '工艺路线' },
  { id: 'defects', label: '缺陷代码' },
]
const options = (rows: Row[]) => rows.map((row) => ({ label: optionLabel(row), value: row.id }))
const enabledFields: Field[] = [
  { key: 'code', label: '编码', required: true },
  { key: 'name', label: '名称', required: true },
  { key: 'isEnabled', label: '启用状态', type: 'switch' },
]
const fields = computed<Field[]>(() => {
  const base = enabledFields.map((field) => ({
    ...field,
    disabled: field.key === 'code' && !!selected.value,
  }))
  switch (section.value) {
    case 'organizations':
      return [
        ...base,
        {
          key: 'kind',
          label: '组织类型',
          type: 'select',
          required: true,
          options: Object.entries(labels)
            .filter(([key]) => ['Factory', 'Workshop', 'Line', 'Station'].includes(key))
            .map(([value, label]) => ({ value, label })),
          disabled: !!selected.value,
        },
        {
          key: 'parentId',
          label: '上级组织',
          type: 'select',
          options: options(organizations.value.filter((row) => row.id !== selected.value?.id)),
          hint: '车间归属工厂，产线归属车间，工位归属产线；工厂不选上级。',
        },
        {
          key: 'stationType',
          label: '工位类型',
          hint: '仅工位填写，与工艺工序类型一致，例如 Assembly、Vision。',
        },
      ]
    case 'products':
      return [
        ...base,
        { key: 'specification', label: '规格型号' },
        {
          key: 'trackingMode',
          label: '追溯模式',
          type: 'select',
          required: true,
          options: [
            { label: '单件序列号（SN）', value: 'SN' },
            { label: '批次（Batch）', value: 'Batch' },
          ],
        },
      ]
    case 'processes':
      return [
        ...base,
        { key: 'stationType', label: '工位类型', required: true },
        { key: 'requiresVision', label: '需要视觉检验', type: 'switch', default: false },
        {
          key: 'standardCycleSeconds',
          label: '标准节拍（秒）',
          type: 'number',
          min: 0.001,
          required: true,
        },
      ]
    case 'routes':
      return [
        ...base,
        {
          key: 'productId',
          label: '适用产品',
          type: 'select',
          options: options(products.value),
          required: true,
        },
      ]
    default:
      return [
        ...base,
        { key: 'category', label: '缺陷类别', required: true },
        {
          key: 'severity',
          label: '严重程度',
          type: 'select',
          required: true,
          options: ['Minor', 'Major', 'Critical'].map((value) => ({
            label: ({ Minor: '轻微', Major: '主要', Critical: '严重' } as Record<string, string>)[
              value
            ]!,
            value,
          })),
        },
        {
          key: 'suggestedDisposition',
          label: '处置建议',
          type: 'select',
          options: ['ConfirmNG', 'FalsePositive', 'Rework', 'Scrap', 'Release'].map((value) => ({
            label: (
              {
                ConfirmNG: '确认不良',
                FalsePositive: '误报',
                Rework: '返工',
                Scrap: '报废',
                Release: '授权放行',
              } as Record<string, string>
            )[value]!,
            value,
          })),
        },
      ]
  }
})
const columns = computed(() => {
  const base = [
    { key: 'code', label: '编码' },
    { key: 'name', label: '名称' },
  ]
  const specific: Record<string, any[]> = {
    organizations: [
      { key: 'kind', label: '类型', format: (row: Row) => labels[row.kind] ?? row.kind },
      {
        key: 'parentId',
        label: '上级组织',
        format: (row: Row) => organizations.value.find((x) => x.id === row.parentId)?.name ?? '—',
      },
      { key: 'stationType', label: '工位类型' },
    ],
    products: [
      { key: 'specification', label: '规格型号' },
      {
        key: 'trackingMode',
        label: '追溯模式',
        format: (row: Row) => labels[row.trackingMode] ?? row.trackingMode,
      },
    ],
    processes: [
      { key: 'stationType', label: '工位类型' },
      {
        key: 'requiresVision',
        label: '视觉检验',
        format: (row: Row) => (row.requiresVision ? '是' : '否'),
      },
      { key: 'standardCycleSeconds', label: '标准节拍（秒）' },
    ],
    routes: [
      {
        key: 'productId',
        label: '产品',
        format: (row: Row) => products.value.find((x) => x.id === row.productId)?.name ?? '—',
      },
    ],
    defects: [
      { key: 'category', label: '类别' },
      { key: 'severity', label: '级别' },
      { key: 'suggestedDisposition', label: '处置建议' },
    ],
  }
  return [
    ...base,
    ...specific[section.value]!,
    { key: 'isEnabled', label: '状态', format: (row: Row) => (row.isEnabled ? '启用' : '停用') },
  ]
})
const tree = computed(() => {
  const nodes: Row[] = organizations.value.map((row) => ({
    ...row,
    label: `${row.code} ${row.name}`,
    children: [] as Row[],
  }))
  const map = new Map(nodes.map((row) => [row.id, row]))
  const roots: Row[] = []
  for (const row of nodes) {
    const parent = map.get(row.parentId)
    if (parent) parent.children.push(row)
    else roots.push(row)
  }
  return roots
})
async function loadOptions() {
  try {
    ;[organizations.value, products.value, processes.value] = await Promise.all([
      all('/organizations'),
      all('/products'),
      all('/processes'),
    ])
  } catch (error) {
    showError(error)
  }
}
function edit(row?: Row) {
  selected.value = row ? { ...row } : undefined
  dialog.value = true
}
async function save(values: Row) {
  if (values.parentId === '') values.parentId = null
  await (selected.value
    ? put(`/${section.value}/${selected.value.id}`, values)
    : post(`/${section.value}`, values))
  ElMessage.success('已保存')
  await loadOptions()
}
async function showVersions(row: Row) {
  route.value = row
  try {
    const result = await get<Row[] | { items: Row[] }>(`/routes/${row.id}/versions`)
    versions.value = Array.isArray(result) ? result : result.items
  } catch (error) {
    showError(error)
  }
}
function addStep() {
  steps.value.push({
    sequence: steps.value.length + 1,
    processId: '',
    stationType: '',
    requiresVision: false,
    standardCycleSeconds: 1,
  })
}
function chooseProcess(step: Row) {
  const process = processes.value.find((p) => p.id === step.processId)
  if (process)
    Object.assign(step, {
      stationType: process.stationType,
      requiresVision: process.requiresVision,
      standardCycleSeconds: process.standardCycleSeconds,
    })
}
async function createVersion() {
  if (steps.value.length === 0 || steps.value.some((step) => !step.processId)) {
    ElMessage.warning('至少添加一道工序，并选择工序。')
    return
  }
  pending.value = true
  try {
    await post(`/routes/${route.value!.id}/versions`, {
      steps: steps.value.map((step, index) => ({ ...step, sequence: index + 1 })),
    })
    versionDialog.value = false
    await showVersions(route.value!)
    ElMessage.success('新版本已创建')
  } catch (error) {
    showError(error)
  } finally {
    pending.value = false
  }
}
async function publish(row: Row) {
  try {
    await ElMessageBox.confirm(
      `发布 ${route.value?.code} v${row.number}？发布后该版本不可原位修改。`,
      '发布工艺路线',
      { type: 'warning' },
    )
    await post(`/routes/${route.value!.id}/versions/${row.number}/publish`, {
      version: row.version,
    })
    await showVersions(route.value!)
    ElMessage.success('已发布')
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  }
}
watch(section, () => (route.value = undefined))
onMounted(loadOptions)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>基础主数据</h1>
        <p>维护组织、产品、工艺和缺陷字典，作为生产业务的统一基准。</p>
      </div>
    </div>
    <el-tabs v-model="section"
      ><el-tab-pane v-for="item in sections" :key="item.id" :name="item.id" :label="item.label"
    /></el-tabs>
    <div class="master-layout" :class="{ 'with-tree': section === 'organizations' }">
      <aside v-if="section === 'organizations'" class="organization-tree">
        <h3>工厂组织结构</h3>
        <el-tree
          :data="tree"
          node-key="id"
          default-expand-all
          empty-text="暂无组织"
          :expand-on-click-node="false"
        />
      </aside>
      <div class="card table-card">
        <DataTable ref="table" :path="`/${section}`" :columns="columns"
          ><template #toolbar
            ><el-button v-if="can('masterdata.write')" type="primary" @click="edit()"
              >新增{{ sections.find((x) => x.id === section)?.label }}</el-button
            ></template
          ><template #actions="{ row }"
            ><el-button v-if="can('masterdata.write')" link type="primary" @click="edit(row)"
              >编辑</el-button
            ><el-button v-if="section === 'routes'" link type="primary" @click="showVersions(row)"
              >工艺版本</el-button
            ></template
          ></DataTable
        >
      </div>
    </div>
    <el-dialog
      v-model="dialog"
      :title="`${selected ? '编辑' : '新增'}${sections.find((x) => x.id === section)?.label}`"
      width="580px"
      destroy-on-close
      ><RecordForm
        :fields="fields"
        :initial="selected"
        :submit="save"
        @saved="
          () => {
            dialog = false
            table?.reload()
          }
        "
        @cancel="dialog = false"
    /></el-dialog>
    <el-drawer
      :model-value="!!route"
      :title="`${route?.code ?? ''} · 工艺版本`"
      size="760px"
      @close="route = undefined"
      ><el-button
        v-if="can('masterdata.write')"
        type="primary"
        @click="
          () => {
            steps = []
            addStep()
            versionDialog = true
          }
        "
        >创建新版本</el-button
      ><el-empty v-if="versions.length === 0" description="尚无工艺版本" /><el-card
        v-for="version in versions"
        :key="version.id"
        class="version-card"
        ><template #header
          ><div class="section-toolbar">
            <strong>v{{ version.number }}</strong
            ><el-tag :type="version.status === 'Published' ? 'success' : 'info'">{{
              labels[version.status] ?? version.status
            }}</el-tag
            ><el-button
              v-if="version.status === 'Draft' && can('masterdata.write')"
              type="primary"
              size="small"
              @click="publish(version)"
              >发布版本</el-button
            >
          </div></template
        ><el-table :data="version.steps" border
          ><el-table-column prop="sequence" label="顺序" width="65" /><el-table-column label="工序"
            ><template #default="{ row }">{{
              processes.find((x) => x.id === row.processId)?.name ?? row.processId
            }}</template></el-table-column
          ><el-table-column prop="stationType" label="工位类型" /><el-table-column label="视觉"
            ><template #default="{ row }">{{
              row.requiresVision ? '需要' : '无需'
            }}</template></el-table-column
          ><el-table-column prop="standardCycleSeconds" label="节拍（秒）" /></el-table></el-card
    ></el-drawer>
    <el-dialog v-model="versionDialog" title="新工艺版本" width="760px"
      ><p class="muted">按执行顺序添加工序，发布后不可覆盖。新变更需新建版本。</p>
      <div v-for="(step, index) in steps" :key="index" class="route-step">
        <span>{{ index + 1 }}</span><el-select
          v-model="step.processId"
          filterable
          placeholder="选择工序"
          @change="chooseProcess(step)"
          ><el-option
            v-for="process in processes.filter((x) => x.isEnabled)"
            :key="process.id"
            :label="optionLabel(process)"
            :value="process.id" /></el-select
        ><el-input-number
          v-model="step.standardCycleSeconds"
          :min="0.001"
          controls-position="right"
        /><span>秒</span><el-checkbox v-model="step.requiresVision">视觉检验</el-checkbox
        ><el-button type="danger" link @click="steps.splice(index, 1)">移除</el-button>
      </div>
      <el-button @click="addStep">添加工序</el-button
      ><template #footer
        ><el-button @click="versionDialog = false">取消</el-button
        ><el-button type="primary" :loading="pending" @click="createVersion"
          >保存草稿版本</el-button
        ></template
      ></el-dialog
    >
  </section>
</template>
