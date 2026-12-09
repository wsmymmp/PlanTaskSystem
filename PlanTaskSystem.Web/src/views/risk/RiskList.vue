<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="query.projectId" placeholder="全部项目" clearable style="width: 200px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-select v-model="query.status" placeholder="全部状态" clearable style="width: 130px" @change="loadData">
            <el-option label="已识别" :value="0" />
            <el-option label="应对中" :value="1" />
            <el-option label="已关闭" :value="2" />
          </el-select>
          <el-select v-model="levelFilter" placeholder="全部等级" clearable style="width: 120px" @change="loadData">
            <el-option label="严重" value="严重" />
            <el-option label="高" value="高" />
            <el-option label="中" value="中" />
            <el-option label="低" value="低" />
          </el-select>
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <el-button v-if="canManage" type="primary" :icon="Plus" @click="openDialog()">登记风险</el-button>
      </div>

      <el-table v-loading="loading" :data="filtered" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="title" label="风险描述" min-width="240" show-overflow-tooltip />
        <el-table-column prop="projectName" label="项目" min-width="150" show-overflow-tooltip />
        <el-table-column prop="category" label="类别" width="80" />
        <el-table-column label="概率×影响" width="110" align="center">
          <template #default="{ row }">{{ row.probability }} × {{ row.impact }}</template>
        </el-table-column>
        <el-table-column label="等级" width="90">
          <template #default="{ row }">
            <el-tag :type="levelType(row.levelName)" size="small">{{ row.levelName }}（{{ row.level }}）</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="ownerName" label="责任人" width="90" />
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusType(row.status)" size="small">{{ row.statusName }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="mitigation" label="应对措施" min-width="200" show-overflow-tooltip />
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="{ row }">
            <template v-if="canManage">
              <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
              <el-button link type="danger" @click="remove(row)">删除</el-button>
            </template>
            <span v-else class="muted">—</span>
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

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑风险' : '登记风险'" width="560px">
      <el-form :model="form" label-width="90px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="风险描述" required>
          <el-input v-model="form.title" maxlength="100" show-word-limit placeholder="例如：客户需求变更频繁导致工期顺延" />
        </el-form-item>
        <el-form-item label="类别">
          <el-select v-model="form.category" style="width: 160px">
            <el-option label="进度" value="进度" />
            <el-option label="成本" value="成本" />
            <el-option label="技术" value="技术" />
            <el-option label="资源" value="资源" />
            <el-option label="质量" value="质量" />
          </el-select>
        </el-form-item>
        <el-form-item label="发生概率">
          <el-rate v-model="form.probability" :max="5" show-score score-template="{value} 级" />
        </el-form-item>
        <el-form-item label="影响程度">
          <el-rate v-model="form.impact" :max="5" show-score score-template="{value} 级" />
        </el-form-item>
        <el-form-item label="风险等级">
          <el-tag :type="levelType(previewLevel.name)" size="large">
            {{ previewLevel.name }}（{{ form.probability * form.impact }} 分）
          </el-tag>
          <span class="muted tip">系统按 概率×影响 自动评级</span>
        </el-form-item>
        <el-form-item label="责任人" required>
          <el-select v-model="form.ownerUserId" style="width: 100%">
            <el-option v-for="u in users" :key="u.id" :label="`${u.realName}（${u.roleName}）`" :value="u.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-radio-group v-model="form.status">
            <el-radio :label="0">已识别</el-radio>
            <el-radio :label="1">应对中</el-radio>
            <el-radio :label="2">已关闭</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="应对措施">
          <el-input v-model="form.mitigation" type="textarea" :rows="3" maxlength="200" show-word-limit />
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
import { deleteRisk, getRiskPage, saveRisk } from '@/api/risk'
import { getProjectPage } from '@/api/project'
import { getUserPage } from '@/api/user'
import { getRole } from '@/utils/auth'

const canManage = computed(() => ['admin', 'manager'].includes(getRole()))

const projects = ref([])
const users = ref([])
const list = ref([])
const total = ref(0)
const loading = ref(false)
const levelFilter = ref('')
const query = reactive({ pageIndex: 1, pageSize: 10, projectId: null, status: null })

const filtered = computed(() =>
  levelFilter.value ? list.value.filter((x) => x.levelName === levelFilter.value) : list.value
)

const dialogVisible = ref(false)
const saving = ref(false)
const form = reactive({
  id: 0, projectId: null, title: '', category: '进度',
  probability: 3, impact: 3, ownerUserId: null, status: 0, mitigation: ''
})

const previewLevel = computed(() => {
  const score = form.probability * form.impact
  if (score >= 16) return { name: '严重', type: 'danger' }
  if (score >= 10) return { name: '高', type: 'warning' }
  if (score >= 5) return { name: '中', type: 'info' }
  return { name: '低', type: 'success' }
})

function levelType(name) {
  if (name === '严重') return 'danger'
  if (name === '高') return 'warning'
  if (name === '中') return 'info'
  return 'success'
}

function statusType(status) {
  return status === 2 ? 'success' : status === 1 ? 'warning' : 'info'
}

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
    const res = await getRiskPage({ ...query })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id, projectId: row.projectId, title: row.title, category: row.category,
      probability: row.probability, impact: row.impact, ownerUserId: row.ownerUserId,
      status: row.status, mitigation: row.mitigation || ''
    })
  } else {
    Object.assign(form, {
      id: 0, projectId: query.projectId || projects.value[0]?.id || null,
      title: '', category: '进度', probability: 3, impact: 3,
      ownerUserId: users.value[0]?.id || null, status: 0, mitigation: ''
    })
  }
  dialogVisible.value = true
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.title.trim()) return ElMessage.warning('请填写风险描述')
  if (!form.ownerUserId) return ElMessage.warning('请选择责任人')

  saving.value = true
  try {
    const res = await saveRisk({ ...form })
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
  await ElMessageBox.confirm(`确认删除风险「${row.title}」？`, '提示', { type: 'warning' })
  const res = await deleteRisk(row.id)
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
.tip {
  margin-left: 8px;
}
</style>
