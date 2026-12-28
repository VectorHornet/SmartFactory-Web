<script setup lang="ts">
import { ElButton, ElTag, ElAlert } from 'element-plus'
import { onMounted, ref } from 'vue'
import { fetchHealth } from '../api/health'
import type { HealthResponse } from '../api/health'
import { errorText, formatDate } from '../api/client'
const live = ref<HealthResponse>(),
  ready = ref<HealthResponse>(),
  liveError = ref(''),
  readyError = ref(''),
  loading = ref(false)
async function refresh() {
  loading.value = true
  liveError.value = ''
  readyError.value = ''
  const responses = await Promise.allSettled([
    fetchHealth('/health/live'),
    fetchHealth('/health/ready'),
  ])
  if (responses[0].status === 'fulfilled') live.value = responses[0].value
  else liveError.value = errorText(responses[0].reason)
  if (responses[1].status === 'fulfilled') ready.value = responses[1].value
  else readyError.value = errorText(responses[1].reason)
  loading.value = false
}
onMounted(refresh)
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>系统连接检查</h1>
        <p>检查 API 存活与数据库依赖，不将连接成功视为业务验收。</p>
      </div>
      <el-button type="primary" :loading="loading" @click="refresh">重新检查</el-button>
    </div>
    <div class="connection-grid">
      <article class="card">
        <div class="section-toolbar">
          <h2>API 服务</h2>
          <el-tag :type="liveError ? 'danger' : live?.status === 'Healthy' ? 'success' : 'info'">{{
            liveError ? '连接失败' : live?.status === 'Healthy' ? '正常' : '尚未就绪'
          }}</el-tag>
        </div>
        <p class="muted">GET /health/live · {{ formatDate(live?.checkedAt) }}</p>
        <el-alert v-if="liveError" :title="liveError" type="error" :closable="false" />
        <p v-else>{{ live?.service ?? '正在检查…' }}</p>
      </article>
      <article class="card">
        <div class="section-toolbar">
          <h2>依赖就绪状态</h2>
          <el-tag
            :type="readyError ? 'danger' : ready?.status === 'Healthy' ? 'success' : 'warning'"
            >{{
              readyError ? '连接失败' : ready?.status === 'Healthy' ? '已就绪' : '未就绪'
            }}</el-tag
          >
        </div>
        <p class="muted">GET /health/ready · {{ formatDate(ready?.checkedAt) }}</p>
        <el-alert v-if="readyError" :title="readyError" type="error" :closable="false" />
        <p v-for="check in ready?.checks" :key="check.name" class="connection-message">
          {{ check.description }}
        </p>
      </article>
    </div>
  </section>
</template>
