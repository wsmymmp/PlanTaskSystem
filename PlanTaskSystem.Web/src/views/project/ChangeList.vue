<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-input v-model="query.keyword" placeholder="变更标题 / 原因" clearable style="width: 200px" @keyup.enter="handleSearch" @clear="handleSearch" />
          <el-select v-model="query.projectId" placeholder="所属项目" clearable filterable style="width: 200px" @change="handleSearch">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-select v-model="query.status" placeholder="状态" clearable style="width: 140px" @change="handleSearch">
            <el-option v-for="(v, k) in statusMap" :key="k" :label="v.text" :value="Number(k)" />
          </el-select>
          <el-button type="primary" :icon="Search" @click="handleSearch">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增变更</el-button>
      </div>

      <el-table :data="list" v-loading="loading" border>
        <el-table-column prop="changeTitle" label="变更标题" min-width="180" />
        <el-table-column prop="projectName" label="所属项目" min-width="150" />
        <el-table-column prop="changeType" label="类型" width="110" />
        <el-table-column prop="applyUserName" label="申请人" width="110" />
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">
              {{ statusMap[row.status]?.text }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="createTime" label="申请时间" width="170" />
        <el-table-column prop="auditRemark" label="审批意见" min-width="140" show-overflow-tooltip />
        <el-table-column label="操作" width="240" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
            <el-button
              v-if="row.status === 0"
              link
              type="success"
              @click="openAudit(row)"
            >审批</el-button>
            <el-button
              v-if="row.status === 0"
              link
              type="warning"
              @click="onCancel(row)"
            >撤销</el-button>
            <el-button link type="danger" @click="onDelete(row)">删除</el-button>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        class="pager"
        layout="total, prev, pager, next"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.pageIndex"
        @current-change="onPageChange"
      />
    </div>

    <!-- 新增 / 编辑弹窗 -->
    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑变更单' : '新增变更单'" width="600px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="100px">
        <el-form-item label="所属项目" prop="projectId">
          <el-select v-model="form.projectId" placeholder="选择项目" filterable style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="变更标题" prop="changeTitle">
          <el-input v-model="form.changeTitle" placeholder="请输入变更标题" />
        </el-form-item>
        <el-form-item label="变更类型" prop="changeType">
          <el-select v-model="form.changeType" placeholder="选择类型" style="width: 100%">
            <el-option v-for="t in typeOptions" :key="t" :label="t" :value="t" />
          </el-select>
        </el-form-item>
        <el-form-item label="变更原因">
          <el-input v-model="form.reason" type="textarea" :rows="3" placeholder="为什么提出变更" />
        </el-form-item>
        <el-form-item label="变更方案">
          <el-input v-model="form.proposal" type="textarea" :rows="3" placeholder="具体变更内容 / 方案" />
        </el-form-item>
        <el-form-item label="影响评估">
          <el-input v-model="form.impact" type="textarea" :rows="3" placeholder="对范围、进度、成本、质量的影响评估" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>

    <!-- 审批弹窗 -->
    <el-dialog v-model="auditVisible" title="变更审批" width="480px">
      <el-form label-width="90px">
        <el-form-item label="变更单">
          <span>{{ auditForm.title }}</span>
        </el-form-item>
        <el-form-item label="审批结论">
          <el-radio-group v-model="auditForm.auditStatus">
            <el-radio :value="1">通过</el-radio>
            <el-radio :value="2">驳回</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="审批意见">
          <el-input v-model="auditForm.auditRemark" type="textarea" :rows="3" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="auditVisible = false">取消</el-button>
        <el-button type="primary" :loading="auditing" @click="onAudit">提交</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Plus } from '@element-plus/icons-vue'
import { getChangePage, saveChange, deleteChange, auditChange, cancelChange } from '@/api/change'
import { getProjectPage } from '@/api/project'

const statusMap = {
  0: { text: '待审批', type: 'warning' },
  1: { text: '已通过', type: 'success' },
  2: { text: '已驳回', type: 'danger' },
  3: { text: '已撤销', type: 'info' }
}

const typeOptions = ['范围变更', '进度变更', '资源变更', '成本变更', '其他']

const list = ref([])
const projects = ref([])
const total = ref(0)
const loading = ref(false)
const saving = ref(false)
const auditing = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10, projectId: null, status: null, keyword: '' })

const dialogVisible = ref(false)
const formRef = ref()
const form = reactive({
  id: 0,
  projectId: null,
  changeTitle: '',
  changeType: '',
  reason: '',
  proposal: '',
  impact: ''
})

const auditVisible = ref(false)
const auditForm = reactive({ id: 0, title: '', auditStatus: 1, auditRemark: '' })

const rules = {
  projectId: [{ required: true, message: '请选择项目', trigger: 'change' }],
  changeTitle: [{ required: true, message: '请输入变更标题', trigger: 'blur' }],
  changeType: [{ required: true, message: '请选择变更类型', trigger: 'change' }]
}

async function loadData() {
  loading.value = true
  try {
    const res = await getChangePage({
      pageIndex: query.pageIndex,
      pageSize: query.pageSize,
      projectId: query.projectId ?? undefined,
      status: query.status ?? undefined,
      keyword: query.keyword || undefined
    })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function loadProjects() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
}

function onPageChange(page) {
  query.pageIndex = page
  loadData()
}

function handleSearch() {
  query.pageIndex = 1
  loadData()
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id,
      projectId: row.projectId,
      changeTitle: row.changeTitle,
      changeType: row.changeType,
      reason: row.reason,
      proposal: row.proposal,
      impact: row.impact
    })
  } else {
    Object.assign(form, {
      id: 0,
      projectId: null,
      changeTitle: '',
      changeType: '',
      reason: '',
      proposal: '',
      impact: ''
    })
  }
  dialogVisible.value = true
}

async function onSave() {
  await formRef.value.validate()
  saving.value = true
  try {
    await saveChange(form)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

async function onDelete(row) {
  await ElMessageBox.confirm(`确认删除变更单「${row.changeTitle}」？`, '提示', { type: 'warning' })
  await deleteChange(row.id)
  ElMessage.success('删除成功')
  loadData()
}

function openAudit(row) {
  Object.assign(auditForm, { id: row.id, title: row.changeTitle, auditStatus: 1, auditRemark: '' })
  auditVisible.value = true
}

async function onAudit() {
  auditing.value = true
  try {
    await auditChange({
      id: auditForm.id,
      auditStatus: auditForm.auditStatus,
      auditRemark: auditForm.auditRemark
    })
    ElMessage.success('审批完成')
    auditVisible.value = false
    loadData()
  } finally {
    auditing.value = false
  }
}

async function onCancel(row) {
  await ElMessageBox.confirm(`确认撤销变更单「${row.changeTitle}」？`, '提示', { type: 'warning' })
  await cancelChange(row.id)
  ElMessage.success('已撤销')
  loadData()
}

onMounted(() => {
  loadData()
  loadProjects()
})
</script>

<style scoped>
.toolbar {
  display: flex;
  gap: 10px;
}

.pager {
  margin-top: 16px;
  justify-content: flex-end;
}
</style>
