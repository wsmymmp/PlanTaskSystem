<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="query.projectId" placeholder="全部项目" clearable style="width: 200px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-select v-model="query.status" placeholder="全部状态" clearable style="width: 130px" @change="loadData">
            <el-option label="未开始" :value="0" />
            <el-option label="进行中" :value="1" />
            <el-option label="已完成" :value="2" />
            <el-option label="已延期" :value="3" />
          </el-select>
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增里程碑</el-button>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="name" label="里程碑名称" min-width="180" show-overflow-tooltip />
        <el-table-column prop="projectName" label="项目" min-width="150" show-overflow-tooltip />
        <el-table-column prop="planDate" label="计划日期" width="120">
          <template #default="{ row }">
            <span :class="{ danger: row.isOverdue }">{{ (row.planDate || '').slice(0, 10) }}</span>
          </template>
        </el-table-column>
        <el-table-column prop="actualDate" label="实际完成" width="120">
          <template #default="{ row }">{{ (row.actualDate || '').slice(0, 10) || '—' }}</template>
        </el-table-column>
        <el-table-column label="任务进度" width="130">
          <template #default="{ row }">
            <el-progress
              :percentage="row.taskCount ? Math.round((row.doneTaskCount / row.taskCount) * 100) : 0"
              :stroke-width="10"
            />
            <span class="muted">{{ row.doneTaskCount }}/{{ row.taskCount }} 项</span>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">{{ statusMap[row.status]?.text }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="ownerName" label="负责人" width="90" />
        <el-table-column prop="remark" label="备注" min-width="160" show-overflow-tooltip />
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
            <el-button link type="danger" @click="remove(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        class="pager"
        layout="total, prev, pager, next"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.pageIndex"
        @current-change="(p) => { query.pageIndex = p; loadData() }"
      />
    </div>

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑里程碑' : '新增里程碑'" width="520px">
      <el-form :model="form" label-width="90px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="名称" required>
          <el-input v-model="form.name" maxlength="60" placeholder="例如：核心功能开发完成" />
        </el-form-item>
        <el-form-item label="计划日期" required>
          <el-date-picker v-model="form.planDate" value-format="YYYY-MM-DD" style="width: 100%" />
        </el-form-item>
        <el-form-item label="状态">
          <el-radio-group v-model="form.status">
            <el-radio :label="0">未开始</el-radio>
            <el-radio :label="1">进行中</el-radio>
            <el-radio :label="2">已完成</el-radio>
            <el-radio :label="3">已延期</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item v-if="form.status === 2" label="实际完成日">
          <el-date-picker v-model="form.actualDate" value-format="YYYY-MM-DD" style="width: 100%" />
        </el-form-item>
        <el-form-item label="负责人" required>
          <el-select v-model="form.ownerUserId" style="width: 100%">
            <el-option v-for="u in users" :key="u.id" :label="u.realName" :value="u.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="form.remark" type="textarea" :rows="2" maxlength="100" show-word-limit />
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
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Search } from '@element-plus/icons-vue'
import { deleteMilestone, getMilestonePage, saveMilestone } from '@/api/milestone'
import { getProjectPage } from '@/api/project'
import { getUserPage } from '@/api/user'

const statusMap = {
  0: { text: '未开始', type: 'info' },
  1: { text: '进行中', type: 'warning' },
  2: { text: '已完成', type: 'success' },
  3: { text: '已延期', type: 'danger' }
}

const projects = ref([])
const users = ref([])
const list = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10, projectId: null, status: null })

const dialogVisible = ref(false)
const saving = ref(false)
const form = reactive({
  id: 0, projectId: null, name: '', planDate: '', actualDate: null, status: 0, ownerUserId: null, remark: ''
})

async function loadOptions() {
  const [p, u] = await Promise.all([
    getProjectPage({ pageIndex: 1, pageSize: 100 }),
    getUserPage({ pageIndex: 1, pageSize: 100 })
  ])
  projects.value = p?.list || []
  users.value = u?.list || []
  await loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getMilestonePage({ ...query })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id, projectId: row.projectId, name: row.name,
      planDate: (row.planDate || '').slice(0, 10),
      actualDate: (row.actualDate || '').slice(0, 10) || null,
      status: row.status, ownerUserId: row.ownerUserId, remark: row.remark || ''
    })
  } else {
    Object.assign(form, {
      id: 0, projectId: query.projectId || projects.value[0]?.id || null,
      name: '', planDate: '', actualDate: null, status: 0,
      ownerUserId: users.value[0]?.id || null, remark: ''
    })
  }
  dialogVisible.value = true
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.name.trim()) return ElMessage.warning('请填写名称')
  if (!form.planDate) return ElMessage.warning('请选择计划日期')
  if (!form.ownerUserId) return ElMessage.warning('请选择负责人')

  saving.value = true
  try {
    const payload = { ...form, planDate: `${form.planDate} 00:00:00`, actualDate: form.actualDate ? `${form.actualDate} 00:00:00` : null }
    const res = await saveMilestone(payload)
    ElMessage.success(res?.msg || '保存成功')
    dialogVisible.value = false
    await loadData()
  } catch (e) {
    ElMessage.error(e?.message || '保存失败')
  } finally {
    saving.value = false
  }
}

async function remove(row) {
  await ElMessageBox.confirm(`确认删除里程碑「${row.name}」？关联任务会保留但不再挂里程碑。`, '提示', { type: 'warning' })
  const res = await deleteMilestone(row.id)
  ElMessage.success(res?.msg || '已删除')
  await loadData()
}

onMounted(loadOptions)
</script>

<style scoped>
.toolbar {
  display: flex;
  gap: 10px;
  align-items: center;
  flex-wrap: wrap;
}
.pager {
  margin-top: 12px;
  justify-content: flex-end;
}
.muted {
  color: #909399;
  font-size: 12px;
}
.danger {
  color: #f56c6c;
  font-weight: 600;
}
</style>
