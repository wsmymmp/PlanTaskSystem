<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-input v-model="query.module" placeholder="模块，如 task / worklog" clearable style="width: 200px" @keyup.enter="loadData" />
          <el-date-picker
            v-model="dateRange"
            type="daterange"
            value-format="YYYY-MM-DD"
            start-placeholder="开始日期"
            end-placeholder="结束日期"
            style="width: 240px"
          />
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <span class="muted">自动记录所有写操作（不记录请求体与密码）</span>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="createTime" label="时间" width="160">
          <template #default="{ row }">{{ (row.createTime || '').replace('T', ' ').slice(0, 19) }}</template>
        </el-table-column>
        <el-table-column prop="module" label="模块" width="110" />
        <el-table-column prop="action" label="操作" min-width="220" show-overflow-tooltip />
        <el-table-column prop="operatorName" label="操作人" width="110" />
        <el-table-column prop="roleCode" label="角色" width="100" />
        <el-table-column label="结果" width="90" align="center">
          <template #default="{ row }">
            <el-tag :type="row.statusCode < 400 ? 'success' : 'danger'" size="small">{{ row.statusCode }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="ip" label="IP" width="140" show-overflow-tooltip />
        <el-table-column prop="detail" label="附加信息" min-width="160" show-overflow-tooltip />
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
  </div>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue'
import { Search } from '@element-plus/icons-vue'
import { getAuditPage } from '@/api/audit'

const list = ref([])
const total = ref(0)
const loading = ref(false)
const dateRange = ref(null)
const query = reactive({ pageIndex: 1, pageSize: 20, module: '' })

async function loadData() {
  loading.value = true
  try {
    const params = { ...query }
    if (dateRange.value?.length === 2) {
      params.start = dateRange.value[0]
      params.end = dateRange.value[1]
    }
    const res = await getAuditPage(params)
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

onMounted(loadData)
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
</style>
