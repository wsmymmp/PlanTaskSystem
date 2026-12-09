<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-input v-model="query.keyword" placeholder="项目名称 / 编号" clearable style="width: 200px" @keyup.enter="handleSearch" @clear="handleSearch" />
          <el-select v-model="query.status" placeholder="全部状态" clearable style="width: 130px" @change="handleSearch">
            <el-option v-for="(v, k) in statusMap" :key="k" :label="v.text" :value="Number(k)" />
          </el-select>
          <el-button type="primary" :icon="Search" @click="handleSearch">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增项目</el-button>
      </div>

      <el-table :data="list" v-loading="loading" border>
        <el-table-column prop="projectName" label="项目名称" min-width="160" />
        <el-table-column prop="projectCode" label="编号" width="120" />
        <el-table-column prop="ownerRealName" label="负责人" width="110" />
        <el-table-column label="周期" width="200">
          <template #default="{ row }">
            {{ row.startDate || '—' }} ~ {{ row.endDate || '—' }}
          </template>
        </el-table-column>
        <el-table-column label="状态" width="100">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">
              {{ statusMap[row.status]?.text }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="进度" width="160">
          <template #default="{ row }">
            <el-progress :percentage="row.progress" :stroke-width="8" />
          </template>
        </el-table-column>
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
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
    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑项目' : '新增项目'" width="560px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="90px">
        <el-form-item label="项目名称" prop="projectName">
          <el-input v-model="form.projectName" placeholder="请输入项目名称" />
        </el-form-item>
        <el-form-item label="项目编号">
          <el-input v-model="form.projectCode" placeholder="可选" />
        </el-form-item>
        <el-form-item label="负责人" prop="ownerUserId">
          <el-select v-model="form.ownerUserId" placeholder="选择负责人" style="width: 100%">
            <el-option v-for="u in users" :key="u.id" :label="u.realName" :value="u.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="归属团队">
          <el-select v-model="form.teamId" placeholder="可选" clearable style="width: 100%">
            <el-option v-for="t in teams" :key="t.id" :label="t.teamName" :value="t.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="起止日期">
          <el-date-picker
            v-model="dateRange"
            type="daterange"
            range-separator="~"
            start-placeholder="开始"
            end-placeholder="结束"
            style="width: 100%"
          />
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="form.status" style="width: 100%">
            <el-option v-for="(v, k) in statusMap" :key="k" :label="v.text" :value="Number(k)" />
          </el-select>
        </el-form-item>
        <el-form-item label="进度">
          <el-slider v-model="form.progress" :max="100" show-input />
        </el-form-item>
        <el-form-item label="项目描述">
          <el-input v-model="form.projectDesc" type="textarea" :rows="3" />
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
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Plus } from '@element-plus/icons-vue'
import { getProjectPage, saveProject, deleteProject } from '@/api/project'
import { getUserPage } from '@/api/user'
import { getTeamPage } from '@/api/team'

const statusMap = {
  0: { text: '未开始', type: 'info' },
  1: { text: '进行中', type: 'primary' },
  2: { text: '已完成', type: 'success' },
  3: { text: '暂停', type: 'warning' }
}

const list = ref([])
const total = ref(0)
const loading = ref(false)
const saving = ref(false)
const users = ref([])
const teams = ref([])
const query = reactive({ pageIndex: 1, pageSize: 10, keyword: '', status: null })

const dialogVisible = ref(false)
const formRef = ref()
const dateRange = ref([])
const form = reactive({
  id: 0,
  projectName: '',
  projectCode: '',
  projectDesc: '',
  ownerUserId: null,
  teamId: null,
  status: 0,
  progress: 0
})

const rules = {
  projectName: [{ required: true, message: '请输入项目名称', trigger: 'blur' }],
  ownerUserId: [{ required: true, message: '请选择负责人', trigger: 'change' }]
}

async function loadData() {
  loading.value = true
  try {
    const res = await getProjectPage({
      pageIndex: query.pageIndex,
      pageSize: query.pageSize,
      keyword: query.keyword || undefined,
      status: query.status ?? undefined
    })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function loadOptions() {
  const [u, t] = await Promise.all([
    getUserPage({ pageIndex: 1, pageSize: 100 }),
    getTeamPage({ pageIndex: 1, pageSize: 100 })
  ])
  users.value = u?.list || []
  teams.value = t?.list || []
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
  dateRange.value = []
  if (row) {
    Object.assign(form, {
      id: row.id,
      projectName: row.projectName,
      projectCode: row.projectCode,
      projectDesc: row.projectDesc,
      ownerUserId: row.ownerUserId,
      teamId: row.teamId,
      status: row.status,
      progress: row.progress
    })
    dateRange.value = row.startDate && row.endDate ? [row.startDate, row.endDate] : []
  } else {
    Object.assign(form, {
      id: 0,
      projectName: '',
      projectCode: '',
      projectDesc: '',
      ownerUserId: null,
      teamId: null,
      status: 0,
      progress: 0
    })
  }
  dialogVisible.value = true
}

async function onSave() {
  await formRef.value.validate()
  saving.value = true
  try {
    const payload = {
      ...form,
      startDate: dateRange.value?.[0] || null,
      endDate: dateRange.value?.[1] || null
    }
    await saveProject(payload)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

async function onDelete(row) {
  await ElMessageBox.confirm(`确认删除项目「${row.projectName}」？`, '提示', { type: 'warning' })
  await deleteProject(row.id)
  ElMessage.success('删除成功')
  loadData()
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

.pager {
  margin-top: 16px;
  justify-content: flex-end;
}
</style>
