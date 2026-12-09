<template>
  <div class="page-container">
    <div class="card mb-16">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="projectId" placeholder="全部项目" clearable style="width: 220px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-button :icon="Refresh" @click="loadData">刷新</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增预算科目</el-button>
      </div>

      <el-row :gutter="16">
        <el-col v-for="c in summaryCards" :key="c.label" :xs="12" :sm="6">
          <div class="card stat-card">
            <div class="stat-num" :style="{ color: c.color }">{{ c.value }}</div>
            <div class="stat-label">{{ c.label }}</div>
          </div>
        </el-col>
      </el-row>
    </div>

    <div class="card">
      <div class="card-header">
        <span class="card-title">预算科目明细</span>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="category" label="科目" width="110" />
        <el-table-column prop="projectName" label="项目" min-width="160" show-overflow-tooltip />
        <el-table-column prop="budgetAmount" label="预算金额(元)" width="130" align="right">
          <template #default="{ row }">{{ Number(row.budgetAmount || 0).toLocaleString() }}</template>
        </el-table-column>
        <el-table-column prop="actualAmount" label="实际发生(元)" width="130" align="right">
          <template #default="{ row }">{{ Number(row.actualAmount || 0).toLocaleString() }}</template>
        </el-table-column>
        <el-table-column label="使用率" width="170">
          <template #default="{ row }">
            <el-progress
              :percentage="Math.min(row.usageRate || 0, 100)"
              :stroke-width="10"
              :status="(row.usageRate || 0) > 100 ? 'exception' : (row.usageRate || 0) > 85 ? 'warning' : ''"
            />
          </template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" min-width="180" show-overflow-tooltip />
        <el-table-column label="操作" width="130" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
            <el-button v-if="row.category !== '人力'" link type="danger" @click="remove(row)">删除</el-button>
            <span v-else class="muted">自动累计</span>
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

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑预算科目' : '新增预算科目'" width="500px">
      <el-form :model="form" label-width="100px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%" :disabled="!!form.id">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="科目" required>
          <el-select v-model="form.category" style="width: 160px" :disabled="form.category === '人力' && !!form.id">
            <el-option v-for="c in categories" :key="c" :label="c" :value="c" />
          </el-select>
        </el-form-item>
        <el-form-item label="预算金额" required>
          <el-input-number v-model="form.budgetAmount" :min="0" :max="100000000" :step="1000" style="width: 200px" />
        </el-form-item>
        <el-form-item v-if="form.category !== '人力'" label="实际发生额">
          <el-input-number v-model="form.actualAmount" :min="0" :max="100000000" :step="1000" style="width: 200px" />
        </el-form-item>
        <el-form-item v-else label="实际发生额">
          <el-tag type="info">人力科目按已审批工时 × 时薪自动汇总，无需手工填写</el-tag>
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
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus, Refresh } from '@element-plus/icons-vue'
import { deleteBudget, getBudgetPage, getBudgetSummary, saveBudget } from '@/api/budget'
import { getProjectPage } from '@/api/project'

const categories = ['人力', '采购', '差旅', '外包', '其他']

const projects = ref([])
const projectId = ref(null)
const list = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10 })

const summary = reactive({ budgetTotal: 0, actualTotal: 0, laborCost: 0, usageRate: 0 })

const summaryCards = computed(() => [
  { label: '预算合计(元)', value: Number(summary.budgetTotal || 0).toLocaleString(), color: '#409eff' },
  { label: '实际发生(元)', value: Number(summary.actualTotal || 0).toLocaleString(), color: '#e6a23c' },
  { label: '人工成本(元)', value: Number(summary.laborCost || 0).toLocaleString(), color: '#67c23a' },
  { label: '整体使用率', value: (summary.usageRate || 0) + '%', color: summary.usageRate > 100 ? '#f56c6c' : '#606266' }
])

const dialogVisible = ref(false)
const saving = ref(false)
const form = reactive({ id: 0, projectId: null, category: '采购', budgetAmount: 0, actualAmount: 0, remark: '' })

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  if (!projectId.value && projects.value.length) projectId.value = projects.value[0].id
  await loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getBudgetPage({ ...query, projectId: projectId.value })
    list.value = res?.list || []
    total.value = res?.total || 0

    if (projectId.value) {
      const s = await getBudgetSummary(projectId.value)
      Object.assign(summary, s || {})
    } else {
      Object.assign(summary, {
        budgetTotal: list.value.reduce((n, x) => n + (x.budgetAmount || 0), 0),
        actualTotal: list.value.reduce((n, x) => n + (x.actualAmount || 0), 0),
        laborCost: list.value.filter((x) => x.category === '人力').reduce((n, x) => n + (x.actualAmount || 0), 0),
        usageRate: 0
      })
    }
  } finally {
    loading.value = false
  }
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id, projectId: row.projectId, category: row.category,
      budgetAmount: row.budgetAmount, actualAmount: row.actualAmount, remark: row.remark || ''
    })
  } else {
    Object.assign(form, {
      id: 0, projectId: projectId.value || projects.value[0]?.id || null,
      category: '采购', budgetAmount: 0, actualAmount: 0, remark: ''
    })
  }
  dialogVisible.value = true
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.budgetAmount) return ElMessage.warning('请填写预算金额')

  saving.value = true
  try {
    const res = await saveBudget({ ...form, actualAmount: form.category === '人力' ? 0 : form.actualAmount })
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
  await ElMessageBox.confirm(`确认删除「${row.category}」预算科目？`, '提示', { type: 'warning' })
  const res = await deleteBudget(row.id)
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
.stat-card {
  padding: 14px 16px;
}
.stat-num {
  font-size: 22px;
  font-weight: 600;
}
.stat-label {
  color: #909399;
  font-size: 12px;
  margin-top: 4px;
}
.muted {
  color: #909399;
  font-size: 12px;
}
</style>
