<script setup lang="ts">
import { ElTag } from 'element-plus'
import { computed } from 'vue'
import { label } from '../composables/navigation'
const props = defineProps<{ value: unknown }>()
const type = computed(() =>
  ['OK', 'Running', 'Completed', 'Released', 'Release', 'Good'].includes(String(props.value))
    ? 'success'
    : ['NG', 'Fault', 'Scrap', 'Error', 'Critical', 'Alarm', 'Bad'].includes(String(props.value))
      ? 'danger'
      : [
            'REVIEW',
            'Quarantined',
            'Rework',
            'Paused',
            'Pending',
            'PendingReview',
            'Warning',
          ].includes(String(props.value))
        ? 'warning'
        : 'info',
)
</script>
<template>
  <el-tag :type="type" effect="light">{{ label(value) }}</el-tag>
</template>
