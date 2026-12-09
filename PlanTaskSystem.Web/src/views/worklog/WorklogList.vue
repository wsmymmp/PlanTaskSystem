<template>
  <div class="page-container">
    <el-row :gutter="16" class="mb-16">
      <el-col v-for="c in statCards" :key="c.key" :xs="12" :sm="6">
        <div class="card stat-card">
          <div class="stat-num" :style="{ color: c.color }">{{ c.value }}</div>
          <div class="stat-label">{{ c.label }}</div>
        </div>
      </el-col>
    </el-row>

    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="query.projectId" placeholder="全部项目" clearable style="width: 200px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-select v-model="query.status" placeholder="全部状态" clearable style="width: 130px" @change="loadData">
            <el-option label="待审批" :value="0" />
            <el-option label="已通过" :value="1" />
            <el-option label="已驳回" :value="2" />
          </el-select>
          <el-date-picker
            v-model="dateRange"
            type="daterange"
            value-format="YYYY-MM-DD"
            start-placeholder="开始日期"
            end-placeholder="结束日期"
            style="width: 240px"
            @change="loadData"
          />
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">填报工时</el-button>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="workDate" label="工作日期" width="110" />
        <el-table-column prop="projectName" label="项目" min-width="150" show-overflow-tooltip />
        <el-table-column prop="taskTitle" label="关联任务" min-width="160" show-overflow-tooltip />
        <el-table-column prop="userName" label="填报人" width="90" />
        <el-table-column prop="hours" label="工时(h)" width="80" align="right" />
        <el-table-column prop="content" label="工作内容" min-width="220" show-overflow-tooltip />
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">{{ statusMap[row.status]?.text }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="审批信息" min-width="160">
          <template #default="{ row }">
            <span v-if="row.status === 0" class="muted">待审批</span>
            <span v-else class="muted">{{ row.auditUserName || '—' }} {{ row.auditRemark ? '· ' + row.auditRemark : '' }}</span>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="130" fixed="right">
          <template #default="{ row }">
            <el-button v-if="row.status === 0 && row.userId === myId" link type="primary" @click="openDialog(row)">编辑</el-button>
            <el-button v-if="row.status === 0 && row.userId === myId" link type="danger" @click="remove(row)">删除</el-button>
            <span v-if="row.status !== 0 || row.userId !== myId" class="muted">—</span>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        class="pager"
        layout="total, sizes, prev, pager, next"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.pageIndex"
        @current-change="(p) => { query.pageIndex = p; loadData() }"
        @size-change="(s) => { query.pageSize = s; loadData() }"
      />
    </div>

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑工时' : '填报工时'" width="520px">
      <el-form :model="form" label-width="90px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%" @change="onProjectChange">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="关联任务">
          <el-select v-model="form.taskId" clearable placeholder="可不选" style="width: 100%">
            <el-option v-for="t in taskOptions" :key="t.id" :label="t.taskTitle" :value="t.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="工作日期" required>
          <el-date-picker v-model="form.workDate" value-format="YYYY-MM-DD" style="width: 100%" :disabled-date="disableFuture" />
        </el-form-item>
        <el-form-item label="工时" required>
          <el-input-number v-model="form.hours" :min="0.5" :max="24" :step="0.5" style="width: 160px" />
          <span class="muted tip">0.5 ~ 24 小时</span>
        </el-form-item>
        <el-form-item label="工作内容" required>
          <el-input v-model="form.content" type="textarea" :rows="3" maxlength="200" show-word-limit />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="submit">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Search } from '@element-plus/icons-vue'
import dayjs from 'dayjs'
import { deleteWorklog, getWorklogPage, getWorklogStat, saveWorklog } from '@/api/worklog'
import { getProjectPage } from '@/api/project'
import { getTaskBoard } from '@/api/task'
import { getUser } from '@/utils/auth'

const statusMap = {
  0: { text: '待审批', type: 'warning' },
  1: { text: '已通过', type: 'success' },
  2: { text: '已驳回', type: 'danger' }
}

const myId = computed(() => getUser()?.userId)
const projects = ref([])
const list = ref([])
const total = ref(0)
const loading = ref(false)
const dateRange = ref(null)
const query = reactive({ pageIndex: 1, pageSize: 10, projectId: null, status: null })

const stat = reactive({ totalHours: 0, approvedHours: 0, pendingHours: 0, laborCost: 0 })
const statCards = computed(() => [
  { key: 'total', label: '总工时(h)', value: Number(stat.totalHours || 0).toFixed(1), color: '#409eff' },
  { key: 'approved', label: '已通过工时(h)', value: Number(stat.approvedHours || 0).toFixed(1), color: '#67c23a' },
  { key: 'pending', label: '待审批工时(h)', value: Number(stat.pendingHours || 0).toFixed(1), color: '#e6a23c' },
  { key: 'cost', label: '人工成本(元)', value: Number(stat.laborCost || 0).toFixed(0), color: '#f56c6c' }
])

const dialogVisible = ref(false)
const saving = ref(false)
const taskOptions = ref([])
const form = reactive({ id: 0, projectId: null, taskId: null, workDate: '', hours: 8, content: '' })

const disableFuture = (d) => d.getTime() > Date.now()

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  if (!projects.value.length) return
  if (!query.projectId) query.projectId = projects.value[0].id
  await onProjectChange(query.projectId)
  await loadData()
  await loadStat()
}

async function onProjectChange(pid) {
  if (!pid) {
    taskOptions.value = []
    return
  }
  const res = await getTaskBoard(pid)
  taskOptions.value = res || []
}

async function loadData() {
  loading.value = true
  try {
    const params = { ...query }
    if (dateRange.value?.length === 2) {
      params.start = dateRange.value[0]
      params.end = dateRange.value[1]
    }
    const res = await getWorklogPage(params)
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function loadStat() {
  const params = { projectId: query.projectId }
  if (dateRange.value?.length === 2) {
    params.start = dateRange.value[0]
    params.end = dateRange.value[1]
  }
  const res = await getWorklogStat(params)
  Object.assign(stat, res || {})
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id,
      projectId: row.projectId,
      taskId: row.taskId,
      workDate: (row.workDate || '').slice(0, 10),
      hours: row.hours,
      content: row.content
    })
  } else {
    Object.assign(form, {
      id: 0,
      projectId: query.projectId || projects.value[0]?.id || null,
      taskId: null,
      workDate: dayjs().format('YYYY-MM-DD'),
      hours: 8,
      content: ''
    })
    onProjectChange(form.projectId)
  }
  dialogVisible.value = true
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.workDate) return ElMessage.warning('请选择工作日期')
  if (!form.content.trim()) return ElMessage.warning('请填写工作内容')

  saving.value = true
  try {
    const res = await saveWorklog({ ...form, workDate: `${form.workDate} 00:00:00` })
    ElMessage.success(res?.msg || '保存成功')
    dialogVisible.value = false
    await loadData()
    await loadStat()
  } catch (e) {
    ElMessage.error(e?.message || '保存失败')
  } finally {
    saving.value = false
  }
}

async function remove(row) {
  await ElMessageBox.confirm(`确认删除 ${row.workDate} 的 ${row.hours} 小时工时记录？`, '提示', { type: 'warning' })
  const res = await deleteWorklog(row.id)
  ElMessage.success(res?.msg || '已删除')
  await loadData()
  await loadStat()
}

onMounted(loadOptions)
</script>

<style scoped>
.stat-card {
  padding: 16px 18px;
}
.stat-num {
  font-size: 26px;
  font-weight: 600;
}
.stat-label {
  color: #909399;
  font-size: 13px;
  margin-top: 4px;
}
.toolbar {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
  align-items: center;
}
.pager {
  margin-top: 12px;
  justify-content: flex-end;
}
.muted {
  color: #909399;
  font-size: 12px;
}
.tip {
  margin-left: 8px;
}
</style>
