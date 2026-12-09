<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <span class="card-title">站内通知</span>
        <div class="toolbar">
          <el-checkbox v-model="unreadOnly" @change="loadData">只看未读</el-checkbox>
          <el-button size="small" :disabled="!unreadCount" @click="readAll">全部标记已读</el-button>
        </div>
      </div>

      <el-empty v-if="!loading && !list.length" description="暂无通知" />

      <div v-else v-loading="loading" class="notice-list">
        <div
          v-for="n in list"
          :key="n.id"
          class="notice-item"
          :class="{ unread: n.isRead === 0 }"
        >
          <div class="notice-main">
            <div class="notice-title">
              <i v-if="n.isRead === 0" class="unread-dot"></i>
              <el-tag size="small" :type="typeTag(n.type)">{{ typeName(n.type) }}</el-tag>
              <span>{{ n.title }}</span>
            </div>
            <div class="notice-content">{{ n.content }}</div>
            <div class="notice-meta muted">{{ (n.createTime || '').replace('T', ' ').slice(0, 16) }}</div>
          </div>
          <div class="notice-actions">
            <el-button v-if="n.link" link type="primary" @click="go(n)">查看</el-button>
            <el-button v-if="n.isRead === 0" link @click="readOne(n)">标记已读</el-button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import { getNotificationList, readAllNotifications, readNotification } from '@/api/notification'

const router = useRouter()
const list = ref([])
const loading = ref(false)
const unreadOnly = ref(false)
const unreadCount = ref(0)

const typeMap = {
  worklog: { name: '工时', tag: 'warning' },
  risk: { name: '风险', tag: 'danger' },
  document: { name: '文档', tag: 'info' },
  system: { name: '系统', tag: 'info' }
}

const typeName = (t) => typeMap[t]?.name || '系统'
const typeTag = (t) => typeMap[t]?.tag || 'info'

async function loadData() {
  loading.value = true
  try {
    list.value = (await getNotificationList(unreadOnly.value)) || []
    unreadCount.value = list.value.filter((n) => n.isRead === 0).length
  } finally {
    loading.value = false
  }
}

async function readOne(n) {
  await readNotification(n.id)
  n.isRead = 1
  unreadCount.value = Math.max(unreadCount.value - 1, 0)
}

async function readAll() {
  const res = await readAllNotifications()
  ElMessage.success(res?.msg || '已全部标记为已读')
  await loadData()
}

function go(n) {
  if (!n.link) return
  const path = n.link.startsWith('/') ? n.link : `/${n.link}`
  if (n.isRead === 0) readOne(n)
  router.push(path)
}

onMounted(loadData)
</script>

<style scoped>
.card-title {
  font-weight: 600;
}
.toolbar {
  display: flex;
  gap: 10px;
  align-items: center;
}
.notice-list {
  display: flex;
  flex-direction: column;
}
.notice-item {
  display: flex;
  justify-content: space-between;
  gap: 16px;
  padding: 12px 14px;
  border-bottom: 1px solid #f2f3f5;
  align-items: flex-start;
}
.notice-item.unread {
  background: #f5faff;
}
.notice-title {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 14px;
  font-weight: 500;
}
.unread-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: #f56c6c;
  display: inline-block;
}
.notice-content {
  color: #606266;
  font-size: 13px;
  margin: 4px 0 2px;
  line-height: 1.6;
}
.notice-meta {
  font-size: 12px;
}
.notice-actions {
  white-space: nowrap;
}
.muted {
  color: #909399;
}
</style>
