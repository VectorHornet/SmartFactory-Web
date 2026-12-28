<script setup lang="ts">
import { ElEmpty } from 'element-plus'
import { nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import * as echarts from 'echarts/core'
import { LineChart, BarChart, PieChart } from 'echarts/charts'
import { GridComponent, TooltipComponent, LegendComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
echarts.use([
  LineChart,
  BarChart,
  PieChart,
  GridComponent,
  TooltipComponent,
  LegendComponent,
  CanvasRenderer,
])
const props = defineProps<{ option: Record<string, unknown>; empty?: boolean; height?: number }>()
const emit = defineEmits<{ select: [params: Record<string, unknown>] }>()
const host = ref<HTMLDivElement>()
let chart: echarts.ECharts | undefined
let observer: ResizeObserver | undefined
async function draw() {
  await nextTick()
  if (!host.value || props.empty) {
    chart?.dispose()
    chart = undefined
    return
  }
  chart ??= echarts.init(host.value)
  chart.setOption(props.option, true)
  chart.off('click')
  chart.on('click', (params) => emit('select', params as unknown as Record<string, unknown>))
  chart.resize()
}
watch(() => [props.option, props.empty], draw, { deep: true })
onMounted(() => {
  void draw()
  observer = new ResizeObserver(() => chart?.resize())
  if (host.value) observer.observe(host.value)
})
onBeforeUnmount(() => {
  observer?.disconnect()
  chart?.dispose()
})
</script>
<template>
  <div class="chart-panel" :style="{ height: `${height ?? 280}px` }">
    <el-empty v-if="empty" description="当前区间暂无数据" :image-size="70" />
    <div ref="host" class="chart-host" v-show="!empty" />
  </div>
</template>
