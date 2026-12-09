<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-input v-model="query.keyword" placeholder="团队名称" clearable style="width: 200px" @keyup.enter="handleSearch" @clear="handleSearch" />
          <el-button type="primary" @click="handleSearch">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增团队</el-button>
      </div>

      <el-table :data="list" v-loading="loading" border>
        <el-table-column prop="teamName" label="团队名称" min-width="160" />
        <el-table-column prop="teamDesc" label="描述" min-width="200" show-overflow-tooltip />
        <el-table-column prop="createRealName" label="创建人" width="120" />
        <el-table-column label="操作" width="220" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">编辑</el-button>
            <el-button link type="success" @click="openMembers(row)">成员</el-button>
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

    <!-- 新增 / 编辑 -->
    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑团队' : '新增团队'" width="480px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="80px">
        <el-form-item label="团队名称" prop="teamName">
          <el-input v-model="form.teamName" placeholder="请输入团队名称" />
        </el-form-item>
        <el-form-item label="描述">
          <el-input v-model="form.teamDesc" type="textarea" :rows="3" />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="onSave">保存</el-button>
      </template>
    </el-dialog>

    <!-- 成员管理抽屉 -->
    <el-drawer v-model="memberVisible" title="团队成员" size="380px">
      <div class="member-add">
        <el-select v-model="addUserId" placeholder="选择成员" style="width: 200px">
          <el-option v-for="u in users" :key="u.id" :label="u.realName" :value="u.id" />
        </el-select>
        <el-select v-model="addRole" style="width: 110px">
          <el-option label="成员" :value="0" />
          <el-option label="负责人" :value="1" />
        </el-select>
        <el-button type="primary" @click="onAddMember">添加</el-button>
      </div>
      <el-table :data="members" border size="small">
        <el-table-column prop="realName" label="姓名" min-width="120" />
        <el-table-column label="角色" width="100">
          <template #default="{ row }">
            <el-tag :type="row.role === 1 ? 'warning' : 'info'" size="small">
              {{ row.role === 1 ? '负责人' : '成员' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="90">
          <template #default="{ row }">
            <el-button link type="danger" @click="onRemoveMember(row)">移除</el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-drawer>
  </div>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus } from '@element-plus/icons-vue'
import { getTeamPage, saveTeam, deleteTeam, addMember, removeMember, getMemberList } from '@/api/team'
import { getUserPage } from '@/api/user'

const list = ref([])
const total = ref(0)
const loading = ref(false)
const saving = ref(false)
const users = ref([])
const query = reactive({ pageIndex: 1, pageSize: 10, keyword: '' })

const dialogVisible = ref(false)
const formRef = ref()
const form = reactive({ id: 0, teamName: '', teamDesc: '' })
const rules = { teamName: [{ required: true, message: '请输入团队名称', trigger: 'blur' }] }

const memberVisible = ref(false)
const currentTeam = ref(null)
const members = ref([])
const addUserId = ref(null)
const addRole = ref(0)

async function loadData() {
  loading.value = true
  try {
    const res = await getTeamPage({ pageIndex: query.pageIndex, pageSize: query.pageSize, keyword: query.keyword || undefined })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

async function loadUsers() {
  const u = await getUserPage({ pageIndex: 1, pageSize: 100 })
  users.value = u?.list || []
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
    Object.assign(form, { id: row.id, teamName: row.teamName, teamDesc: row.teamDesc })
  } else {
    Object.assign(form, { id: 0, teamName: '', teamDesc: '' })
  }
  dialogVisible.value = true
}

async function onSave() {
  await formRef.value.validate()
  saving.value = true
  try {
    await saveTeam(form)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

async function onDelete(row) {
  await ElMessageBox.confirm(`确认删除团队「${row.teamName}」？成员将一并移除。`, '提示', { type: 'warning' })
  await deleteTeam(row.id)
  ElMessage.success('删除成功')
  loadData()
}

async function openMembers(row) {
  currentTeam.value = row
  memberVisible.value = true
  await loadMembers()
}

async function loadMembers() {
  members.value = (await getMemberList(currentTeam.value.id)) || []
}

async function onAddMember() {
  if (!addUserId.value) return ElMessage.warning('请选择成员')
  await addMember(currentTeam.value.id, addUserId.value, addRole.value)
  ElMessage.success('添加成功')
  addUserId.value = null
  loadMembers()
}

async function onRemoveMember(row) {
  await removeMember(currentTeam.value.id, row.userId)
  ElMessage.success('已移除')
  loadMembers()
}

onMounted(() => {
  loadData()
  loadUsers()
})
</script>

<style scoped>
.pager {
  margin-top: 16px;
  justify-content: flex-end;
}

.member-add {
  display: flex;
  gap: 8px;
  margin-bottom: 16px;
  flex-wrap: wrap;
}

@media (max-width: 767px) {
  .member-add .el-select {
    flex: 1;
    min-width: 120px;
  }
}
</style>
