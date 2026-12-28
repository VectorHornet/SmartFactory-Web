<script setup lang="ts">
import {
  ElConfigProvider,
  ElButton,
  ElDropdown,
  ElDropdownMenu,
  ElDropdownItem,
} from 'element-plus'
import { computed, defineAsyncComponent, onMounted, watch } from 'vue'
import { ElMessageBox } from 'element-plus'
import zhCn from 'element-plus/es/locale/lang/zh-cn'
import LoginPage from './pages/LoginPage.vue'
const MasterDataPage = defineAsyncComponent(() => import('./pages/MasterDataPage.vue'))
const SystemPage = defineAsyncComponent(() => import('./pages/SystemPage.vue'))
const WorkOrdersPage = defineAsyncComponent(() => import('./pages/WorkOrdersPage.vue'))
const ProductionPage = defineAsyncComponent(() => import('./pages/ProductionPage.vue'))
const DevicesPage = defineAsyncComponent(() => import('./pages/DevicesPage.vue'))
const VisionPage = defineAsyncComponent(() => import('./pages/VisionPage.vue'))
const QualityPage = defineAsyncComponent(() => import('./pages/QualityPage.vue'))
const TracePage = defineAsyncComponent(() => import('./pages/TracePage.vue'))
const AnalyticsPage = defineAsyncComponent(() => import('./pages/AnalyticsPage.vue'))
const HealthPage = defineAsyncComponent(() => import('./pages/HealthPage.vue'))
import { auth, can, logout, realtimeStatus, showError, validateSession } from './api/client'
import { startRealtime, stopRealtime } from './api/realtime'
import { currentPage, navigate } from './composables/navigation'
const menus = [
  { id: 'dashboard', label: '首页总览', symbol: '▦', permission: 'analytics.read' },
  { id: 'production', label: '生产管理', symbol: '▤', permission: 'production.read' },
  { id: 'work-orders', label: '工单管理', symbol: '▥', permission: 'production.read' },
  { id: 'devices', label: '设备管理', symbol: '◈', permission: 'devices.read' },
  { id: 'vision', label: '视觉检测', symbol: '◎', permission: 'vision.read' },
  { id: 'quality', label: '质量管理', symbol: '◇', permission: 'quality.read' },
  { id: 'trace', label: '质量追溯', symbol: '⌕', permission: 'trace.read' },
  { id: 'analytics', label: '数据分析', symbol: '▧', permission: 'analytics.read' },
  { id: 'masterdata', label: '基础数据', symbol: '▣', permission: 'masterdata.read' },
  { id: 'system', label: '系统设置', symbol: '⚙', permission: 'system.manage' },
]
const allowedMenus = computed(() => menus.filter((menu) => can(menu.permission)))
const title = computed(
  () => menus.find((menu) => menu.id === currentPage.value)?.label ?? '系统连接检查',
)
const roleNames: Record<string, string> = {
  Admin: '系统管理员',
  Planner: '生产计划员',
  Operator: '生产操作员',
  Quality: '质量工程师',
  Equipment: '设备工程师',
  Viewer: '只读用户',
}
const roleText = computed(
  () => auth.session?.user.roles.map((role) => roleNames[role] ?? role).join(' / ') ?? '',
)
async function signOut() {
  try {
    await ElMessageBox.confirm('确认退出当前会话？', '退出登录', { type: 'warning' })
    await logout()
  } catch (error) {
    if (error !== 'cancel' && error !== 'close') showError(error)
  }
}
watch(
  () => auth.session?.user.id,
  async (id) => {
    if (id) {
      if (
        currentPage.value !== 'health' &&
        !allowedMenus.value.some((menu) => menu.id === currentPage.value)
      )
        navigate(allowedMenus.value[0]?.id ?? 'health')
      await startRealtime()
    } else await stopRealtime()
  },
  { immediate: true },
)
watch(currentPage, (page) => {
  if (auth.session && page !== 'health' && !allowedMenus.value.some((menu) => menu.id === page))
    navigate(allowedMenus.value[0]?.id ?? 'health')
})
onMounted(validateSession)
</script>
<template>
  <el-config-provider :locale="zhCn"
    ><div v-if="!auth.initialized" class="boot-screen">正在验证会话…</div>
    <template v-else-if="!auth.session"
      ><template v-if="currentPage === 'health'"
        ><div class="public-health">
          <el-button @click="navigate('dashboard')">返回登录</el-button
          ><HealthPage /></div></template
      ><template v-else
        ><LoginPage /><a class="login-health" href="#/health">检查服务连接</a></template
      ></template
    >
    <div v-else class="workspace-shell">
      <header class="app-header">
        <a
          class="brand"
          href="#/dashboard"
          @click.prevent="navigate(allowedMenus[0]?.id ?? 'health')"
          ><span class="brand-square">SF</span>SmartFactory</a
        ><span class="header-divider"></span><span class="header-page">{{ title }}</span>
        <div class="header-spacer"></div>
        <span class="realtime-state" :class="{ 'is-connected': realtimeStatus === '实时已连接' }">{{
          realtimeStatus
        }}</span><span class="version-badge">V1.0 · 管理平台</span
        ><el-dropdown trigger="click"
          ><button class="user-menu">
            <span class="avatar">{{ auth.session.user.displayName.slice(0, 1) }}</span><span
              >{{ auth.session.user.displayName }}<small>{{ roleText }}</small></span
            ><span>⌄</span></button
          ><template #dropdown
            ><el-dropdown-menu
              ><el-dropdown-item @click="navigate('health')">系统连接检查</el-dropdown-item
              ><el-dropdown-item divided @click="signOut"
                >退出登录</el-dropdown-item
              ></el-dropdown-menu
            ></template
          ></el-dropdown
        >
      </header>
      <aside class="app-sidebar">
        <div class="sidebar-caption">SMART FACTORY</div>
        <nav>
          <a
            v-for="menu in allowedMenus"
            :key="menu.id"
            :href="`#/${menu.id}`"
            class="navigation-item"
            :class="{ active: currentPage === menu.id }"
            :aria-current="currentPage === menu.id ? 'page' : undefined"
            @click.prevent="navigate(menu.id)"
            ><span class="navigation-symbol">{{ menu.symbol }}</span
            >{{ menu.label }}</a
          >
        </nav>
        <div class="sidebar-footer">
          <span>轻量制造 · 质量可追溯</span><span>MES / 设备集成 / 视觉质检</span>
        </div>
      </aside>
      <main class="main-content">
        <AnalyticsPage
          v-if="currentPage === 'dashboard' || currentPage === 'analytics'"
          :key="currentPage"
        /><ProductionPage v-else-if="currentPage === 'production'" /><WorkOrdersPage
          v-else-if="currentPage === 'work-orders'"
        /><DevicesPage v-else-if="currentPage === 'devices'" /><VisionPage
          v-else-if="currentPage === 'vision'"
        /><QualityPage v-else-if="currentPage === 'quality'" /><TracePage
          v-else-if="currentPage === 'trace'"
        /><MasterDataPage v-else-if="currentPage === 'masterdata'" /><SystemPage
          v-else-if="currentPage === 'system'"
        /><HealthPage v-else-if="currentPage === 'health'" />
      </main></div
  ></el-config-provider>
</template>
