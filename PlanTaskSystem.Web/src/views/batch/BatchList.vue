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
          </el-select>
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增批次</el-button>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="batchNo" label="批次号" width="150" />
        <el-table-column prop="projectName" label="项目" min-width="160" show-overflow-tooltip />
        <el-table-column prop="planQty" label="计划数量" width="100" align="right" />
        <el-table-column prop="doneQty" label="完成数量" width="100" align="right" />
        <el-table-column label="完成率" width="150">
          <template #default="{ row }">
            <el-progress :percentage="row.progress || 0" :stroke-width="10" />
          </template>
        </el-table-column>
        <el-table-column label="起止日期" width="200">
          <template #default="{ row }">
            {{ (row.startDate || '').slice(0, 10) }} ~ {{ (row.endDate || '').slice(0, 10) }}
          </template>
        </el-table-column>
        <el-table-column label="状态" width="90">
          <template #default="{ row }">
            <el-tag :type="statusMap[row.status]?.type" size="small">{{ statusMap[row.status]?.text }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" min-width="150" show-overflow-tooltip />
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

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑批次' : '新增批次'" width="520px">
      <el-form :model="form" label-width="90px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="批次号" required>
          <el-input v-model="form.batchNo" maxlength="30" placeholder="例如：ERP-B20261101（不可重复）" />
        </el-form-item>
        <el-form-item label="计划数量">
          <el-input-number v-model="form.planQty" :min="1" :max="99999" style="width: 160px" />
        </el-form-item>
        <el-form-item label="完成数量">
          <el-input-number v-model="form.doneQty" :min="0" :max="99999" style="width: 160px" />
        </el-form-item>
        <el-form-item label="开始日期">
          <el-date-picker v-model="form.startDate" value-format="YYYY-MM-DD" style="width: 100%" />
        </el-form-item>
        <el-form-item label="结束日期">
          <el-date-picker v-model="form.endDate" value-format="YYYY-MM-DD" style="width: 100%" />
        </el-form-item>
        <el-form-item label="状态">
          <el-radio-group v-model="form.status">
            <el-radio :label="0">未开始</el-radio>
            <el-radio :label="1">进行中</el-radio>
            <el-radio :label="2">已完成</el-radio>
          </el-radio-group>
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
import { deleteBatch, getBatchPage, saveBatch } from '@/api/batch'
import { getProjectPage } from '@/api/project'

const statusMap = {
  0: { text: '未开始', type: 'info' },
  1: { text: '进行中', type: 'warning' },
  2: { text: '已完成', type: 'success' }
}

const projects = ref([])
const list = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10, projectId: null, status: null })

const dialogVisible = ref(false)
const saving = ref(false)
const form = reactive({
  id: 0, projectId: null, batchNo: '', planQty: 100, doneQty: 0,
  startDate: '', endDate: '', status: 0, remark: ''
})

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  await loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getBatchPage({ ...query })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

function openDialog(row) {
  if (row) {
    Object.assign(form, {
      id: row.id, projectId: row.projectId, batchNo: row.batchNo,
      planQty: row.planQty, doneQty: row.doneQty,
      startDate: (row.startDate || '').slice(0, 10), endDate: (row.endDate || '').slice(0, 10),
      status: row.status, remark: row.remark || ''
    })
  } else {
    Object.assign(form, {
      id: 0, projectId: query.projectId || projects.value[0]?.id || null,
      batchNo: '', planQty: 100, doneQty: 0, startDate: '', endDate: '', status: 0, remark: ''
    })
  }
  dialogVisible.value = true
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.batchNo.trim()) return ElMessage.warning('请填写批次号')
  if (form.doneQty > form.planQty) return ElMessage.warning('完成数量不能大于计划数量')

  saving.value = true
  try {
    const payload = {
      ...form,
      startDate: form.startDate ? `${form.startDate} 00:00:00` : null,
      endDate: form.endDate ? `${form.endDate} 00:00:00` : null
    }
    const res = await saveBatch(payload)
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
  await ElMessageBox.confirm(`确认删除批次「${row.batchNo}」？`, '提示', { type: 'warning' })
  const res = await deleteBatch(row.id)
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
</style>
