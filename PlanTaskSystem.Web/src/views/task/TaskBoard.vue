<template>
  <div class="page-container">
    <div class="card board-toolbar">
      <div class="toolbar">
        <el-select v-model="projectId" placeholder="全部项目" clearable filterable style="width: 200px" @change="loadData">
          <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
        </el-select>
        <el-button type="primary" :icon="Refresh" @click="loadData">刷新</el-button>
      </div>
      <span class="muted">拖拽卡片即可变更任务状态；逾期任务由系统判定，归入待开始列展示</span>
    </div>

    <div class="board" v-loading="loading">
      <div
        v-for="col in columns"
        :key="col.status"
        class="column"
        :class="{ 'column-over': dragOverStatus === col.status }"
        @dragover.prevent
        @drop="onDrop($event, col.status)"
        @dragleave="onDragLeave"
      >
        <div class="column-head">
          <el-tag :type="col.tagType" size="small">{{ col.title }}</el-tag>
          <span class="column-count">{{ groups[col.status]?.length || 0 }}</span>
        </div>

        <div
          v-for="task in groups[col.status]"
          :key="task.id"
          class="card-item"
          :class="{ dragging: dragId === task.id }"
          draggable="true"
          @dragstart="onDragStart($event, task)"
          @dragend="onDragEnd"
        >
          <div class="card-title">{{ task.taskTitle }}</div>

          <div class="card-meta">
            <el-tag v-if="task.isTimeConflict === 1" type="danger" size="small">时间冲突</el-tag>
            <el-tag v-if="task.status === 3" type="danger" size="small">逾期</el-tag>
            <el-tag :type="priorityMap[task.priority]?.type" size="small">
              {{ priorityMap[task.priority]?.text || '普通' }}
            </el-tag>
          </div>

          <div class="card-row muted">
            <span>{{ task.projectName || '未归属项目' }}</span>
            <span>{{ task.userName }}</span>
          </div>

          <div class="card-row muted">
            <span v-if="task.startTime">{{ formatTime(task.startTime) }}</span>
            <span v-if="task.endTime">~ {{ formatTime(task.endTime) }}</span>
          </div>

          <el-progress :percentage="task.progress" :stroke-width="6" />
        </div>

        <div v-if="!groups[col.status]?.length" class="column-empty">拖拽任务到此处</div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { Refresh } from '@element-plus/icons-vue'
import dayjs from 'dayjs'
import { getTaskBoard, updateTaskStatus } from '@/api/task'
import { getProjectPage } from '@/api/project'

const loading = ref(false)
const projects = ref([])
const projectId = ref(null)
const allTasks = ref([])
const dragId = ref(null)
const dragOverStatus = ref(null)

const columns = [
  { status: 0, title: '待开始', tagType: 'info' },
  { status: 1, title: '进行中', tagType: 'primary' },
  { status: 2, title: '已完成', tagType: 'success' }
]

const priorityMap = {
  1: { text: '低', type: 'info' },
  2: { text: '中', type: 'warning' },
  3: { text: '高', type: 'danger' }
}

// 逾期(3)任务归入待开始列展示；其余按状态分组
const groups = computed(() => {
  const result = { 0: [], 1: [], 2: [] }
  allTasks.value.forEach((t) => {
    const key = t.status === 3 ? 0 : t.status
    if (result[key]) result[key].push(t)
  })
  return result
})

function formatTime(t) {
  return t ? dayjs(t).format('MM-DD HH:mm') : ''
}

async function loadData() {
  loading.value = true
  try {
    allTasks.value = (await getTaskBoard(projectId.value)) || []
  } finally {
    loading.value = false
  }
}

async function loadProjects() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
}

function onDragStart(event, task) {
  dragId.value = task.id
  event.dataTransfer.effectAllowed = 'move'
  event.dataTransfer.setData('text/plain', String(task.id))
}

function onDragEnd() {
  dragId.value = null
  dragOverStatus.value = null
}

function onDragLeave() {
  dragOverStatus.value = null
}

async function onDrop(event, targetStatus) {
  event.preventDefault()
  dragOverStatus.value = null

  const taskId = Number(event.dataTransfer.getData('text/plain') || dragId.value)
  const task = allTasks.value.find((t) => t.id === taskId)
  if (!task) return

  const currentKey = task.status === 3 ? 0 : task.status
  if (currentKey === targetStatus) return

  // 乐观更新：先改本地分组，失败回滚
  const oldStatus = task.status
  task.status = targetStatus

  try {
    await updateTaskStatus({ id: task.id, status: targetStatus })
    ElMessage.success('状态已更新')
    loadData()
  } catch (err) {
    task.status = oldStatus
    ElMessage.error('更新失败，已回滚')
  }
}

onMounted(() => {
  loadData()
  loadProjects()
})
</script>

<style scoped>
.board-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 10px;
  margin-bottom: 16px;
}

.toolbar {
  display: flex;
  gap: 10px;
}

.board {
  display: flex;
  gap: 16px;
  overflow-x: auto;
  padding-bottom: 8px;
}

.column {
  flex: 1;
  min-width: 250px;
  background: #f7f8fa;
  border-radius: 10px;
  padding: 12px;
  min-height: 320px;
  transition: background 0.15s;
}

.column-over {
  background: #ecf5ff;
  outline: 1px dashed #409eff;
}

.column-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 12px;
}

.column-count {
  color: #909399;
  font-size: 13px;
}

.card-item {
  background: #fff;
  border-radius: 8px;
  padding: 12px;
  margin-bottom: 10px;
  box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);
  cursor: grab;
}

.card-item.dragging {
  opacity: 0.5;
}

.card-title {
  font-weight: 600;
  margin-bottom: 8px;
  word-break: break-all;
}

.card-meta {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
  margin-bottom: 8px;
}

.card-row {
  display: flex;
  justify-content: space-between;
  gap: 8px;
  font-size: 12px;
  margin-bottom: 6px;
}

.column-empty {
  text-align: center;
  color: #c0c4cc;
  font-size: 13px;
  padding: 30px 0;
}

@media (max-width: 767px) {
  .board {
    flex-wrap: nowrap;
  }
}
</style>
