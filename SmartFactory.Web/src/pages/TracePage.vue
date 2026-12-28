<script setup lang="ts">
import {
  ElInput,
  ElButton,
  ElTag,
  ElAlert,
  ElTable,
  ElTableColumn,
  ElTimeline,
  ElTimelineItem,
  ElEmpty,
} from 'element-plus'
import { onMounted, ref } from 'vue'
import StatusTag from '../components/StatusTag.vue'
import { formatDate, get, showError, type Row } from '../api/client'
import { navigate, pageContext } from '../composables/navigation'
function defectDetails(value: unknown): Row[] {
  try {
    const parsed = typeof value === 'string' ? JSON.parse(value) : value
    return Array.isArray(parsed) ? parsed : []
  } catch {
    return []
  }
}
const trackingCode = ref(String(pageContext.value.trackingCode ?? '')),
  trace = ref<Row>(),
  loading = ref(false),
  workOrderId = ref('')
async function search() {
  if (!trackingCode.value.trim()) return
  loading.value = true
  try {
    trace.value = await get(`/trace/${encodeURIComponent(trackingCode.value.trim())}`)
    workOrderId.value = ''
  } catch (error) {
    trace.value = undefined
    showError(error)
  } finally {
    loading.value = false
  }
}
onMounted(() => {
  if (trackingCode.value) void search()
})
</script>
<template>
  <section class="page-block">
    <div class="page-title">
      <div>
        <h1>产品质量追溯</h1>
        <p>按单件 SN 或批次串联工单、工序、设备、检验与人工处置。</p>
      </div>
    </div>
    <div class="card trace-search">
      <el-input
        v-model="trackingCode"
        clearable
        placeholder="扫描或输入产品SN / 批次号，例如 SN-A-000128"
        @keyup.enter="search"
      /><el-button type="primary" :loading="loading" @click="search">查询履历</el-button>
    </div>
    <template v-if="trace"
      ><div class="trace-title">
        <h2>{{ trace.trackingCode }}</h2>
        <el-tag type="info">{{ trace.workOrders?.length ?? 0 }} 张关联工单</el-tag>
      </div>
      <el-alert
        v-if="trace.workOrders?.length > 1"
        title="同一追溯码命中多张工单，下方按工单上下文分别展示；请核对工单、产品和批次。"
        type="warning"
        show-icon
        :closable="false"
      />
      <div class="card table-card">
        <h3>关联工单</h3>
        <el-table :data="trace.workOrders" border
          ><el-table-column prop="workOrderNo" label="工单" /><el-table-column
            prop="productName"
            label="产品" /><el-table-column prop="lineName" label="产线" /><el-table-column
            prop="planQuantity"
            label="计划数量" /><el-table-column
            prop="completedQuantity"
            label="完成数量" /><el-table-column label="状态"
            ><template #default="{ row }"
              ><StatusTag :value="row.status" /></template></el-table-column
        ></el-table>
      </div>
      <div class="trace-columns">
        <div class="card">
          <h3>完整过程时间线</h3>
          <el-timeline v-if="trace.timeline?.length" class="trace-timeline"
            ><el-timeline-item
              v-for="(event, index) in trace.timeline"
              :key="`${event.entityId}-${index}`"
              :timestamp="formatDate(event.at)"
              placement="top"
              :type="event.type?.includes('Quality') ? 'warning' : 'primary'"
              ><h4>{{ event.title }}</h4>
              <p>{{ event.detail }}</p></el-timeline-item
            ></el-timeline
          ><el-empty v-else description="暂无过程事件" />
        </div>
        <div class="trace-side">
          <div class="card">
            <h3>工序与设备</h3>
            <el-table :data="trace.operations" border empty-text="暂无工序记录"
              ><el-table-column prop="workOrderNo" label="工单" /><el-table-column
                prop="sequence"
                label="工序"
                width="65" /><el-table-column prop="stationCode" label="工位" /><el-table-column
                prop="attempt"
                label="次数"
                width="65" /><el-table-column label="状态"
                ><template #default="{ row }"
                  ><StatusTag :value="row.status" /></template></el-table-column
            ></el-table>
          </div>
          <div class="card">
            <h3>视觉检测与证据</h3>
            <el-table :data="trace.visionInspections" border empty-text="暂无视觉记录"
              ><el-table-column label="配方"
                ><template #default="{ row }"
                  >{{ row.recipeCode }} v{{ row.recipeVersion }}</template
                ></el-table-column
              ><el-table-column prop="deviceCode" label="设备" /><el-table-column label="结果"
                ><template #default="{ row }"
                  ><StatusTag :value="row.status" /></template></el-table-column
              ><el-table-column label="证据"
                ><template #default="{ row }"
                  ><el-button
                    link
                    type="primary"
                    @click="
                      () => {
                        navigate('vision', {
                          inspectionId: row.id,
                          trackingCode: trace?.trackingCode,
                        })
                      }
                    "
                    >原图 / 标注图</el-button
                  ></template
                ></el-table-column
              ></el-table
            >
          </div>
          <div class="card">
            <h3>检验与缺陷历史快照</h3>
            <el-table :data="trace.qualityInspections" border empty-text="暂无检验"
              ><el-table-column prop="workOrderNo" label="工单" /><el-table-column label="结果"
                ><template #default="{ row }"
                  ><StatusTag :value="row.result" /></template></el-table-column
              ><el-table-column label="缺陷 / 等级 / 位置" min-width="210"
                ><template #default="{ row }"
                  ><div
                    v-for="(defect, index) in defectDetails(row.defectDetailsJson)"
                    :key="index"
                  >
                    {{ defect.name ?? defect.code }} · {{ defect.severity }} ·
                    {{ defect.location || row.location || '—' }}
                  </div></template
                ></el-table-column
              ></el-table
            >
            <h3 class="section-heading">质量处置</h3>
            <el-table :data="trace.dispositions" border empty-text="暂无处置"
              ><el-table-column label="处置"
                ><template #default="{ row }"
                  ><StatusTag :value="row.disposition" /></template></el-table-column
              ><el-table-column prop="reason" label="原因" /><el-table-column
                prop="reviewerName"
                label="复核人"
              /><el-table-column label="时间"
                ><template #default="{ row }">{{
                  formatDate(row.reviewedAt)
                }}</template></el-table-column
              ></el-table
            >
          </div>
        </div>
      </div></template
    ><el-empty v-else description="输入SN或批次号查询完整履历" />
  </section>
</template>
