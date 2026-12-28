<script setup lang="ts">
import {
  ElTabs,
  ElTabPane,
  ElButton,
  ElDialog,
  ElDrawer,
  ElDescriptions,
  ElDescriptionsItem,
} from 'element-plus'
import { computed, onMounted, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import DataTable from '../components/DataTable.vue'
import RecordForm from '../components/RecordForm.vue'
import type { Field } from '../components/RecordForm.vue'
import { all, formatDate, post, put, showError, type Row } from '../api/client'
const tab = ref('users'),
  table = ref<InstanceType<typeof DataTable>>(),
  roles = ref<Row[]>([]),
  dialog = ref(false),
  selected = ref<Row>(),
  audit = ref<Row>()
const permissions = [
  'system.manage',
  'masterdata.read',
  'masterdata.write',
  'production.read',
  'production.plan',
  'production.execute',
  'devices.read',
  'devices.manage',
  'devices.ingest',
  'vision.read',
  'vision.manage',
  'vision.execute',
  'quality.read',
  'quality.review',
  'quality.release',
  'analytics.read',
  'trace.read',
]
const permissionNames: Record<string, string> = {
  'system.manage': '系统管理',
  'masterdata.read': '主数据查看',
  'masterdata.write': '主数据维护',
  'production.read': '生产查看',
  'production.plan': '生产计划',
  'production.execute': '生产执行',
  'devices.read': '设备查看',
  'devices.manage': '设备配置',
  'devices.ingest': '设备上报',
  'vision.read': '视觉查看',
  'vision.manage': '配方管理',
  'vision.execute': '视觉检测',
  'quality.read': '质量查看',
  'quality.review': '质量复核',
  'quality.release': '质量放行',
  'analytics.read': '分析查看',
  'trace.read': '追溯查询',
}
const fields = computed<Field[]>(() =>
  tab.value === 'users'
    ? [
        { key: 'userName', label: '用户名', required: true, disabled: !!selected.value },
        { key: 'displayName', label: '显示名称', required: true },
        {
          key: 'password',
          label: selected.value ? '新密码（留空不修改）' : '密码',
          type: 'password',
          required: !selected.value,
          hint: '10～128位，包含字母和数字。',
        },
        {
          key: 'roleIds',
          label: '角色',
          type: 'multi',
          required: true,
          options: roles.value.map((role) => ({
            label: `${role.name} (${role.code})`,
            value: role.id,
          })),
        },
        { key: 'isEnabled', label: '账户状态', type: 'switch' },
      ]
    : [
        { key: 'code', label: '角色代码', required: true, disabled: !!selected.value },
        { key: 'name', label: '角色名称', required: true },
        {
          key: 'permissions',
          label: '权限',
          type: 'multi',
          options: permissions.map((value) => ({ label: permissionNames[value]!, value })),
        },
      ],
)
const columns = computed(() =>
  tab.value === 'users'
    ? [
        { key: 'userName', label: '用户名' },
        { key: 'displayName', label: '显示名称' },
        { key: 'roles', label: '角色', format: (row: Row) => (row.roles ?? []).join('、') },
        {
          key: 'isEnabled',
          label: '状态',
          format: (row: Row) => (row.isEnabled ? '启用' : '停用'),
        },
      ]
    : tab.value === 'roles'
      ? [
          { key: 'code', label: '角色代码' },
          { key: 'name', label: '名称' },
          {
            key: 'permissions',
            label: '权限数量',
            format: (row: Row) => String(row.permissions?.length ?? 0),
          },
        ]
      : [
          {
            key: 'occurredAt',
            label: '操作时间',
            format: (row: Row) => formatDate(row.occurredAt),
          },
          { key: 'actorName', label: '操作人' },
          { key: 'action', label: '动作' },
          { key: 'entityType', label: '对象类型' },
          { key: 'entityId', label: '对象ID' },
          { key: 'summary', label: '操作摘要' },
          { key: 'ipAddress', label: '来源IP' },
        ],
)
async function refreshRoles() {
  try {
    roles.value = await all('/roles')
  } catch (error) {
    showError(error)
  }
}
function edit(row?: Row) {
  selected.value = row ? { ...row, password: '' } : undefined
  dialog.value = true
}
async function save(values: Row) {
  if (selected.value)
    await ElMessageBox.confirm(
      '确认修改账户或角色权限？受影响用户的权限将由服务端重新校验。',
      '确认系统配置',
      { type: 'warning' },
    )
  if (!values.password) delete values.password
  await (selected.value
    ? put(`/${tab.value}/${selected.value.id}`, values)
    : post(`/${tab.value}`, values))
  await refreshRoles()
  ElMessage.success('已保存')
}
const summary = (value: unknown) =>
  typeof value === 'string' ? value : JSON.stringify(value, null, 2)
onMounted(refreshRoles)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>系统设置</h1>
        <p>账户、角色与关键业务审计。</p>
      </div>
    </div>
    <el-tabs v-model="tab"
      ><el-tab-pane label="用户管理" name="users" /><el-tab-pane
        label="角色权限"
        name="roles" /><el-tab-pane label="审计日志" name="audit-logs"
    /></el-tabs>
    <div class="card table-card">
      <DataTable ref="table" :path="`/${tab}`" :columns="columns"
        ><template #toolbar
          ><el-button v-if="tab !== 'audit-logs'" type="primary" @click="edit()"
            >新增{{ tab === 'users' ? '用户' : '角色' }}</el-button
          ></template
        ><template #actions="{ row }"
          ><el-button
            link
            type="primary"
            @click="tab === 'audit-logs' ? (audit = row) : edit(row)"
            >{{ tab === 'audit-logs' ? '查看变更' : '编辑' }}</el-button
          ></template
        ></DataTable
      >
    </div>
    <el-dialog
      v-model="dialog"
      :title="`${selected ? '编辑' : '新增'}${tab === 'users' ? '用户' : '角色'}`"
      width="600px"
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
        @cancel="dialog = false" /></el-dialog
    ><el-drawer :model-value="!!audit" title="审计记录" size="650px" @close="audit = undefined"
      ><el-descriptions v-if="audit" :column="1" border
        ><el-descriptions-item
          v-for="key in [
            'actorName',
            'action',
            'entityType',
            'entityId',
            'occurredAt',
            'summary',
            'ipAddress',
            'client',
          ]"
          :key="key"
          :label="key"
          >{{ audit[key] ?? '—' }}</el-descriptions-item
        ></el-descriptions
      >
      <h3 class="section-heading">变更前</h3>
      <pre class="audit-value">{{ summary(audit?.before) }}</pre>
      <h3 class="section-heading">变更后</h3>
      <pre class="audit-value">{{ summary(audit?.after) }}</pre>
    </el-drawer>
  </section>
</template>
