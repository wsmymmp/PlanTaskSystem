<template>
  <div class="login-wrap">
    <div class="login-card card">
      <div class="login-title">
        <el-icon :size="28" color="#409eff"><Briefcase /></el-icon>
        <h2>项目工作计划管理系统</h2>
        <p>Project Plan & Task Management</p>
      </div>

      <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent>
        <el-form-item label="账号" prop="userName">
          <el-input v-model="form.userName" placeholder="请输入账号" :prefix-icon="User" size="large" />
        </el-form-item>
        <el-form-item label="密码" prop="password">
          <el-input
            v-model="form.password"
            type="password"
            placeholder="请输入密码"
            :prefix-icon="Lock"
            size="large"
            show-password
            @keyup.enter="onSubmit"
          />
        </el-form-item>
        <el-button type="primary" size="large" class="login-btn" :loading="loading" @click="onSubmit">
          登 录
        </el-button>
      </el-form>
    </div>
  </div>
</template>

<script setup>
import { ref, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { User, Lock, Briefcase } from '@element-plus/icons-vue'
import { login } from '@/api/auth'
import { setToken, setUser } from '@/utils/auth'

const router = useRouter()
const formRef = ref()
const loading = ref(false)

const form = reactive({ userName: '', password: '' })

const rules = {
  userName: [{ required: true, message: '请输入账号', trigger: 'blur' }],
  password: [{ required: true, message: '请输入密码', trigger: 'blur' }]
}

async function onSubmit() {
  await formRef.value.validate()
  loading.value = true
  try {
    const data = await login(form)
    setToken(data.token)
    setUser({
      userId: data.userId,
      userName: data.userName,
      realName: data.realName,
      roleCode: data.roleCode,
      roleName: data.roleName
    })
    ElMessage.success('登录成功')
    router.push('/dashboard')
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.login-wrap {
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(135deg, #1f2d3d 0%, #2c5364 100%);
}

.login-card {
  width: 380px;
  max-width: 92vw;
  padding: 36px 32px;
}

@media (max-width: 767px) {
  .login-card {
    padding: 28px 22px;
  }

  .login-title h2 {
    font-size: 17px;
  }
}

.login-title {
  text-align: center;
  margin-bottom: 24px;
}

.login-title h2 {
  margin: 10px 0 4px;
  font-size: 20px;
}

.login-title p {
  margin: 0;
  color: #909399;
  font-size: 12px;
}

.login-btn {
  width: 100%;
  margin-top: 8px;
}
</style>
