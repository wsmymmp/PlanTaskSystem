<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="projectId" placeholder="全部项目" clearable style="width: 200px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-radio-group v-model="statusFilter" size="small" @change="loadData">
            <el-radio-button :label="0">待审批</el-radio-button>
            <el-radio-button :label="1">已通过</el-radio-button>
            <el-radio-button :label="2">已驳回</el-radio-button>
          </el-radio-group>
          <el-button :icon="Refresh" @click="loadData">刷新</el-button>
        </div>
        <el-tag type="warning" size="small">待审批合计：{{ pendingHours.toFixed(1) }} 小时</el-tag>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="workDate" label="日期" width="110" />
        <el-table-column prop="userName" label="填报人" width="90" />
        <el-table-column prop="projectName" label="项目" min-width="140" show-overflow-tooltip />
        <el-table-column prop="taskTitle" label="任务" min-width="150" show-overflow-tooltip />
        <el-table-column prop="hours" label="工时(h)" width="80" align="right" />
        <el-table-column prop="cost" label="成本(元)" width="90" align="right" />
        <el-table-column prop="content" label="工作内容" min-width="240" show-overflow-tooltip />
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">{{ row.statusName || statusMap[row.status]?.text }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="{ row }">
            <template v-if="row.status === 0">
              <el-button link type="success" @click="openAudit(row, true)">通过</el-button>
              <el-button link type="danger" @click="openAudit(row, false)">驳回</el-button>
            </template>
            <span v-else class="muted">{{ row.auditRemark || '—' }}</span>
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

    <el-dialog v-model="dialogVisible" :title="pass ? '通过工时' : '驳回工时'" width="440px">
      <div class="audit-summary">
        <div><strong>{{ current.userName }}</strong> · {{ current.workDate }} · {{ current.hours }} 小时</div>
        <div class="muted">{{ current.projectName }} / {{ current.taskTitle || '未关联任务' }}</div>
        <div class="muted">{{ current.content }}</div>
      </div>
      <el-form label-width="70px">
        <el-form-item label="审批意见" :required="!pass">
          <el-input v-model="remark" type="textarea" :rows="3" maxlength="100" show-word-limit
            :placeholder="pass ? '可填写补充说明' : '驳回必须说明原因'" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button :type="pass ? 'success' : 'danger'" :loading="saving" @click="submit">确认{{ pass ? '通过' : '驳回' }}</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { Refresh } from '@element-plus/icons-vue'
import { auditWorklog, getWorklogPage } from '@/api/worklog'
import { getProjectPage } from '@/api/project'

const statusMap = {
  0: { text: '待审批', type: 'warning' },
  1: { text: '已通过', type: 'success' },
  2: { text: '已驳回', type: 'danger' }
}

const projects = ref([])
const projectId = ref(null)
const statusFilter = ref(0)
const list = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10 })

const pendingHours = computed(() =>
  list.value.filter((x) => x.status === 0).reduce((sum, x) => sum + (x.hours || 0), 0)
)

const dialogVisible = ref(false)
const saving = ref(false)
const pass = ref(true)
const remark = ref('')
const current = ref({})

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  await loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getWorklogPage({ ...query, projectId: projectId.value, status: statusFilter.value })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

function openAudit(row, isPass) {
  current.value = row
  pass.value = isPass
  remark.value = ''
  dialogVisible.value = true
}

async function submit() {
  if (!pass.value && !remark.value.trim()) return ElMessage.warning('驳回必须填写审批意见')

  saving.value = true
  try {
    const res = await auditWorklog({ id: current.value.id, pass: pass.value, remark: remark.value })
    ElMessage.success(res?.msg || '操作成功')
    dialogVisible.value = false
    await loadData()
  } catch (e) {
    ElMessage.error(e?.message || '操作失败')
  } finally {
    saving.value = false
  }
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
.audit-summary {
  background: #f7f8fa;
  border-radius: 4px;
  padding: 10px 12px;
  margin-bottom: 14px;
  font-size: 13px;
  line-height: 1.7;
}
</style>
