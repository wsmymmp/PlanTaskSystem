<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="filterStatus" placeholder="状态筛选" clearable style="width: 130px">
            <el-option v-for="(v, k) in statusMap" :key="k" :label="v.text" :value="Number(k)" />
          </el-select>
          <el-button type="primary" :icon="Search" @click="loadData">刷新</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增任务</el-button>
      </div>

      <el-table :data="filteredList" v-loading="loading" border>
        <el-table-column prop="title" label="任务标题" min-width="180" />
        <el-table-column prop="userName" label="负责人" width="100" />
        <el-table-column label="优先级" width="90">
          <template #default="{ row }">
            <el-tag :type="priorityMap[row.priority]?.type || 'info'" size="small">
              {{ priorityMap[row.priority]?.text || '低' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="进度" width="130">
          <template #default="{ row }">
            <el-progress :percentage="row.progress || 0" :stroke-width="6" />
          </template>
        </el-table-column>
        <el-table-column label="开始时间" width="150">
          <template #default="{ row }">{{ formatTime(row.start) }}</template>
        </el-table-column>
        <el-table-column label="截止时间" width="150">
          <template #default="{ row }">{{ formatTime(row.end) }}</template>
        </el-table-column>
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">{{ statusMap[row.status]?.text }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="冲突" width="90">
          <template #default="{ row }">
            <el-tag v-if="row.isConflict === 1" type="danger" size="small">时间冲突</el-tag>
            <span v-else class="muted">正常</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="90" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑任务' : '新增任务'" width="600px" class="dialog-responsive">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="90px">
        <el-form-item label="任务标题" prop="taskTitle">
          <el-input v-model="form.taskTitle" placeholder="请输入任务标题" />
        </el-form-item>
        <el-form-item label="所属项目">
          <el-select v-model="form.projectId" placeholder="可选" clearable style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="负责人" prop="userId">
          <el-select v-model="form.userId" placeholder="选择负责人" style="width: 100%">
            <el-option v-for="u in users" :key="u.id" :label="u.realName" :value="u.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="标签">
          <el-select v-model="form.tagIds" multiple placeholder="选择标签" style="width: 100%">
            <el-option v-for="t in tags" :key="t.id" :label="t.tagName" :value="t.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="优先级">
          <el-radio-group v-model="form.priority">
            <el-radio-button v-for="(v, k) in priorityMap" :key="k" :value="Number(k)">{{ v.text }}</el-radio-button>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="进度">
          <el-slider v-model="form.progress" :max="100" show-input />
        </el-form-item>
        <el-form-item label="时间段" prop="timeRange">
          <el-date-picker
            v-model="timeRange"
            type="datetimerange"
            range-separator="~"
            start-placeholder="开始时间"
            end-placeholder="截止时间"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item v-if="form.id" label="调整原因">
          <el-input v-model="form.changeReason" type="textarea" :rows="2" placeholder="本次调整的原因（写入变更记录）" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { Search, Plus } from '@element-plus/icons-vue'
import dayjs from 'dayjs'
import isoWeek from 'dayjs/plugin/isoWeek'
import { getWeekSchedule } from '@/api/dashboard'
import { saveTask } from '@/api/task'
import { getProjectPage } from '@/api/project'
import { getUserPage } from '@/api/user'
import { getTagList } from '@/api/tag'

dayjs.extend(isoWeek)

const statusMap = {
  0: { text: '待开始', type: 'info' },
  1: { text: '进行中', type: 'primary' },
  2: { text: '已完成', type: 'success' },
  3: { text: '逾期', type: 'danger' }
}

const priorityMap = {
  1: { text: '低', type: 'info' },
  2: { text: '中', type: 'warning' },
  3: { text: '高', type: 'danger' }
}

const list = ref([])
const loading = ref(false)
const saving = ref(false)
const users = ref([])
const projects = ref([])
const tags = ref([])
const filterStatus = ref(null)

const dialogVisible = ref(false)
const formRef = ref()
const timeRange = ref([])
const form = reactive(createEmptyForm())

const rules = {
  taskTitle: [{ required: true, message: '请输入任务标题', trigger: 'blur' }],
  userId: [{ required: true, message: '请选择负责人', trigger: 'change' }],
  timeRange: [{ required: true, message: '请选择时间段', trigger: 'change' }]
}

const filteredList = computed(() =>
  filterStatus.value == null ? list.value : list.value.filter((t) => t.status === filterStatus.value)
)

function createEmptyForm() {
  return { id: 0, taskTitle: '', projectId: null, userId: null, tagIds: [], priority: 2, progress: 0, changeReason: '' }
}

async function loadData() {
  loading.value = true
  try {
    const start = dayjs().startOf('isoWeek').format('YYYY-MM-DD HH:mm:ss')
    const end = dayjs().endOf('isoWeek').format('YYYY-MM-DD HH:mm:ss')
    list.value = (await getWeekSchedule(start, end)) || []
  } finally {
    loading.value = false
  }
}

async function loadOptions() {
  const [u, p, t] = await Promise.all([
    getUserPage({ pageIndex: 1, pageSize: 100 }),
    getProjectPage({ pageIndex: 1, pageSize: 100 }),
    getTagList()
  ])
  users.value = u?.list || []
  projects.value = p?.list || []
  tags.value = t || []
}

function openDialog(row) {
  if (row) {
    // 编辑时带上原任务的负责人 / 项目 / 优先级 / 进度，避免保存后这些字段被清空
    Object.assign(form, createEmptyForm(), {
      id: row.id,
      taskTitle: row.title,
      projectId: row.projectId ?? null,
      userId: row.userId ?? null,
      priority: row.priority || 2,
      progress: row.progress || 0,
      changeReason: ''
    })
    timeRange.value = [row.start, row.end]
  } else {
    Object.assign(form, createEmptyForm())
    timeRange.value = []
  }
  dialogVisible.value = true
  formRef.value?.clearValidate()
}

async function onSave() {
  await formRef.value.validate()
  if (!timeRange.value || timeRange.value.length !== 2) {
    ElMessage.warning('请选择任务时间段')
    return
  }
  saving.value = true
  try {
    await saveTask({
      id: form.id,
      taskTitle: form.taskTitle,
      projectId: form.projectId,
      userId: form.userId,
      tagIds: form.tagIds,
      priority: form.priority,
      progress: form.progress,
      startTime: dayjs(timeRange.value[0]).format('YYYY-MM-DD HH:mm:ss'),
      endTime: dayjs(timeRange.value[1]).format('YYYY-MM-DD HH:mm:ss'),
      changeContent: form.id ? '调整任务安排' : '新建任务',
      changeReason: form.changeReason
    })
    ElMessage.success('保存成功')
    dialogVisible.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

function formatTime(t) {
  return t ? dayjs(t).format('MM-DD HH:mm') : '—'
}

onMounted(() => {
  loadData()
  loadOptions()
})
</script>

<style scoped>
.toolbar {
  display: flex;
  gap: 10px;
}

.muted {
  color: #909399;
}
</style>
