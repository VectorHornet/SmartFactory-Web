<script setup lang="ts">
import { ElAlert, ElForm, ElFormItem, ElInput, ElButton } from 'element-plus'
import { ref } from 'vue'
import { login, errorText } from '../api/client'
const userName = ref(''),
  password = ref(''),
  pending = ref(false),
  failure = ref('')
async function submit() {
  if (!userName.value.trim() || !password.value) {
    failure.value = '请输入用户名和密码。'
    return
  }
  pending.value = true
  failure.value = ''
  try {
    await login(userName.value.trim(), password.value)
  } catch (error) {
    failure.value = errorText(error)
  } finally {
    pending.value = false
  }
}
</script>
<template>
  <main class="login-screen">
    <div class="login-intro">
      <div class="login-mark">SF</div>
      <h1>SmartFactory</h1>
      <p>连接生产、设备与质量</p>
      <div class="login-lines">
        <span>MES Lite</span><span>设备只读采集</span><span>视觉质量追溯</span>
      </div>
      <small>SmartFactory V1.0 · 工厂管理平台</small>
    </div>
    <section class="login-panel">
      <h2>登录工作台</h2>
      <p>使用管理员分配的账户登录</p>
      <el-alert v-if="failure" type="error" :title="failure" show-icon :closable="false" /><el-form
        label-position="top"
        @submit.prevent="submit"
        ><el-form-item label="用户名" required
          ><el-input
            v-model="userName"
            autocomplete="username"
            autofocus
            placeholder="请输入用户名" /></el-form-item
        ><el-form-item label="密码" required
          ><el-input
            v-model="password"
            type="password"
            show-password
            autocomplete="current-password"
            placeholder="请输入密码" /></el-form-item
        ><el-button native-type="submit" type="primary" :loading="pending" class="login-submit"
          >登录</el-button
        ></el-form
      >
      <div class="login-note">账户权限由服务端验证，关键业务操作保留审计记录。</div>
    </section>
  </main>
</template>
