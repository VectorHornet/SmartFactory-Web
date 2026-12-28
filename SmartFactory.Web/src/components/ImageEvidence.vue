<script setup lang="ts">
import { ElRadioGroup, ElRadioButton, ElButtonGroup, ElButton, ElEmpty } from 'element-plus'
import { onBeforeUnmount, ref, watch } from 'vue'
import { protectedBlob, errorText } from '../api/client'
const props = defineProps<{
  rawId?: string | null
  annotatedId?: string | null
  rawMissing?: boolean
  annotatedMissing?: boolean
}>()
const mode = ref('annotated'),
  uri = ref(''),
  failure = ref(''),
  loading = ref(false),
  zoom = ref(100)
let loadId = 0
function clear() {
  if (uri.value) URL.revokeObjectURL(uri.value)
  uri.value = ''
}
async function load() {
  const id = ++loadId
  clear()
  failure.value = ''
  zoom.value = 100
  const assetId = mode.value === 'raw' ? props.rawId : props.annotatedId
  const missing = mode.value === 'raw' ? props.rawMissing : props.annotatedMissing
  if (missing) {
    failure.value = '证据文件缺失，已记录诊断，请联系管理员核查归档。'
    return
  }
  if (!assetId) {
    failure.value = '该次异常检测没有可用图像证据。'
    return
  }
  loading.value = true
  try {
    const url = await protectedBlob(`/api/v1/vision/images/${assetId}`)
    if (id !== loadId) URL.revokeObjectURL(url)
    else uri.value = url
  } catch (error) {
    if (id === loadId) failure.value = errorText(error)
  } finally {
    if (id === loadId) loading.value = false
  }
}
watch(
  () => [mode.value, props.rawId, props.annotatedId, props.rawMissing, props.annotatedMissing],
  load,
  { immediate: true },
)
onBeforeUnmount(() => {
  loadId++
  clear()
})
</script>
<template>
  <div class="image-evidence">
    <div class="image-toolbar">
      <el-radio-group v-model="mode" size="small"
        ><el-radio-button value="raw">原图</el-radio-button
        ><el-radio-button value="annotated">标注图</el-radio-button></el-radio-group
      ><el-button-group
        ><el-button size="small" @click="zoom = Math.max(25, zoom - 25)">−</el-button
        ><el-button size="small" @click="zoom = 100">适配窗口</el-button
        ><el-button size="small" @click="zoom = Math.min(400, zoom + 25)"
          >+</el-button
        ></el-button-group
      ><span>{{ zoom }}%</span
      ><a v-if="uri" :href="uri" download="inspection-evidence.png" class="image-download"
        >下载图片</a
      >
    </div>
    <div class="image-canvas" v-loading="loading">
      <el-empty v-if="failure" :description="failure" :image-size="65" /><img
        v-if="uri"
        :src="uri"
        alt="该次检测的图像证据"
        :style="{
          width: `${zoom}%`,
          maxWidth: zoom === 100 ? '100%' : 'none',
          height: zoom === 100 ? '100%' : 'auto',
        }"
        @error="
          () => {
            failure = '图像无法解码或已损坏。'
            clear()
          }
        "
      />
    </div>
  </div>
</template>
