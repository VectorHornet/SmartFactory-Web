<script setup lang="ts">
import {
  ElForm,
  ElAlert,
  ElFormItem,
  ElSwitch,
  ElInputNumber,
  ElSelect,
  ElOption,
  ElDatePicker,
  ElInput,
  ElButton,
} from 'element-plus'
import { reactive, ref, watch } from 'vue'
import type { FormInstance, FormItemRule } from 'element-plus'
import { RequestError, type Row } from '../api/client'
export interface Field {
  key: string
  label: string
  type?: 'text' | 'password' | 'number' | 'select' | 'multi' | 'switch' | 'date' | 'textarea'
  required?: boolean
  options?: { label: string; value: string | number }[]
  min?: number
  max?: number
  disabled?: boolean
  hint?: string
  default?: unknown
}
const props = defineProps<{
  fields: Field[]
  initial?: Row
  submit: (values: Row) => Promise<unknown>
  submitText?: string
}>()
const emit = defineEmits<{ saved: []; cancel: [] }>()
const values = reactive<Row>({}),
  errors = reactive<Record<string, string>>({}),
  pending = ref(false),
  form = ref<FormInstance>(),
  failure = ref('')
watch(
  () => props.initial,
  () => {
    for (const key of Object.keys(values)) delete values[key]
    Object.assign(values, props.initial ?? {})
    for (const field of props.fields)
      if (values[field.key] === undefined)
        values[field.key] =
          field.default ??
          (field.type === 'switch'
            ? true
            : field.type === 'multi'
              ? []
              : field.type === 'number'
                ? 0
                : '')
  },
  { immediate: true, deep: true },
)
function rulesFor(field: Field): FormItemRule[] {
  const rules: FormItemRule[] = []
  if (field.required)
    rules.push({
      required: true,
      message: `请填写${field.label}`,
      trigger: field.type === 'select' || field.type === 'multi' ? 'change' : 'blur',
    })
  rules.push({
    trigger: ['blur', 'change'],
    validator: (_rule, value, callback) => {
      if (value === undefined || value === null || value === '') {
        callback()
        return
      }
      let message = ''
      if (
        field.type === 'number' &&
        (!Number.isFinite(value) ||
          value < (field.min ?? 0) ||
          (field.max !== undefined && value > field.max))
      )
        message = `${field.label}应在${field.min ?? 0}至${field.max ?? '允许的最大值'}之间`
      else if (
        field.type === 'number' &&
        /quantity$|^address$|^port$|^unitId$|Ms$|^offlineThresholdSeconds$/i.test(field.key) &&
        !Number.isInteger(value)
      )
        message = `${field.label}必须为整数`
      else if (field.key === 'userName' && !/^[A-Za-z0-9_.-]{3,100}$/.test(String(value)))
        message = '用户名需3～100位字母、数字、点、下划线或连字符'
      else if (
        field.type === 'password' &&
        (String(value).length < 10 ||
          String(value).length > 128 ||
          !/[A-Za-z]/.test(String(value)) ||
          !/[0-9]/.test(String(value)))
      )
        message = '密码需10～128位，包含字母和数字'
      else if (typeof value === 'string' && field.required && value.trim().length === 0)
        message = `${field.label}不能为空白`
      callback(message ? new Error(message) : undefined)
    },
  })
  return rules
}
async function save() {
  for (const key of Object.keys(errors)) delete errors[key]
  failure.value = ''
  if (!(await form.value?.validate().catch(() => false))) return
  pending.value = true
  try {
    await props.submit({ ...values })
    emit('saved')
  } catch (error) {
    if (error === 'cancel' || error === 'close') return
    if (error instanceof RequestError) {
      failure.value = `${error.message}${error.traceId ? ` · TraceId：${error.traceId}` : ''}`
      if (error.details && typeof error.details === 'object') {
        const details = error.details as Row
        if (typeof details.field === 'string')
          errors[details.field.charAt(0).toLowerCase() + details.field.slice(1)] = error.message
        else
          for (const [key, value] of Object.entries(details.errors ?? details))
            errors[key.charAt(0).toLowerCase() + key.slice(1)] = Array.isArray(value)
              ? value.join('；')
              : String(value)
      }
    } else failure.value = error instanceof Error ? error.message : '保存失败，请重试。'
  } finally {
    pending.value = false
  }
}
</script>
<template>
  <el-form
    ref="form"
    :model="values"
    label-position="top"
    @submit.prevent="save"
    class="record-form"
  >
    <el-alert v-if="failure" :title="failure" type="error" show-icon :closable="false" />
    <el-form-item
      v-for="field in fields"
      :key="field.key"
      :prop="field.key"
      :label="field.label"
      :error="errors[field.key]"
      :rules="rulesFor(field)"
    >
      <el-switch
        v-if="field.type === 'switch'"
        v-model="values[field.key]"
        :disabled="field.disabled"
        active-text="启用"
        inactive-text="停用"
      />
      <el-input-number
        v-else-if="field.type === 'number'"
        v-model="values[field.key]"
        :min="field.min ?? 0"
        :max="field.max"
        :disabled="field.disabled"
        controls-position="right"
      />
      <el-select
        v-else-if="field.type === 'select' || field.type === 'multi'"
        v-model="values[field.key]"
        :multiple="field.type === 'multi'"
        filterable
        clearable
        :disabled="field.disabled"
        :placeholder="`请选择${field.label}`"
        ><el-option
          v-for="option in field.options"
          :key="option.value"
          :label="option.label"
          :value="option.value"
      /></el-select>
      <el-date-picker
        v-else-if="field.type === 'date'"
        v-model="values[field.key]"
        type="datetime"
        value-format="YYYY-MM-DDTHH:mm:ssZ"
        :disabled="field.disabled"
        :placeholder="`请选择${field.label}`"
      />
      <el-input
        v-else
        v-model="values[field.key]"
        :type="
          field.type === 'textarea' ? 'textarea' : field.type === 'password' ? 'password' : 'text'
        "
        :show-password="field.type === 'password'"
        :rows="3"
        :disabled="field.disabled"
        :maxlength="field.type === 'textarea' ? 2000 : 300"
      />
      <div v-if="field.hint" class="field-hint">{{ field.hint }}</div>
    </el-form-item>
    <slot :values="values" />
    <div class="form-actions">
      <el-button @click="emit('cancel')" :disabled="pending">取消</el-button
      ><el-button type="primary" native-type="submit" :loading="pending">{{
        submitText ?? '保存'
      }}</el-button>
    </div>
  </el-form>
</template>
