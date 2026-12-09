<template>
  <div class="page-container">
    <div class="card mb-16">
      <div class="card-header">
        <span class="card-title">Excel 报表导出</span>
        <span class="muted">标准 .xlsx（可直接用 Excel / WPS 打开）</span>
      </div>
      <div class="muted mb-16">选择项目后导出该项目的任务、工时、风险台账；项目汇总报表始终导出全部项目。</div>
      <el-select v-model="projectId" placeholder="选择项目" clearable style="width: 240px">
        <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
      </el-select>
    </div>

    <el-row :gutter="16">
      <el-col v-for="item in items" :key="item.key" :xs="24" :sm="12" :md="6">
        <div class="card export-card">
          <el-icon class="export-icon" :style="{ color: item.color }">
            <component :is="item.icon" />
          </el-icon>
          <div class="export-title">{{ item.title }}</div>
          <div class="muted export-desc">{{ item.desc }}</div>
          <el-button type="primary" plain :loading="loadingKey === item.key" @click="run(item)">导出</el-button>
        </div>
      </el-col>
    </el-row>
  </div>
</template>

<script setup>
import { onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { Calendar, Document, Files, TrendCharts } from '@element-plus/icons-vue'
import { exportProjects, exportRisks, exportTasks, exportWorklogs } from '@/api/export'
import { getProjectPage } from '@/api/project'

const projects = ref([])
const projectId = ref(null)
const loadingKey = ref('')

const items = [
  { key: 'tasks', title: '任务报表', desc: '任务、负责人、起止时间、状态、进度、里程碑', icon: Calendar, color: '#409eff', fn: exportTasks, needProject: true },
  { key: 'worklogs', title: '工时报表', desc: '填报人、日期、工时、审批状态、人工成本', icon: Document, color: '#67c23a', fn: exportWorklogs, needProject: true },
  { key: 'risks', title: '风险台账', desc: '风险描述、概率×影响、等级、责任人、应对措施', icon: TrendCharts, color: '#e6a23c', fn: exportRisks, needProject: true },
  { key: 'projects', title: '项目汇总', desc: '全部项目的进度、任务数、工时、预算执行', icon: Files, color: '#909399', fn: exportProjects, needProject: false }
]

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  if (projects.value.length) projectId.value = projects.value[0].id
}

async function run(item) {
  if (item.needProject && !projectId.value) {
    ElMessage.warning('请先选择项目')
    return
  }
  loadingKey.value = item.key
  try {
    await item.fn(item.needProject ? projectId.value : undefined)
    ElMessage.success(`${item.title}已开始下载`)
  } catch (e) {
    ElMessage.error(e?.message || '导出失败，请稍后重试')
  } finally {
    loadingKey.value = ''
  }
}

onMounted(loadOptions)
</script>

<style scoped>
.card-title {
  font-weight: 600;
}
.export-card {
  text-align: center;
  padding: 22px 16px;
  height: 210px;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: space-between;
}
.export-icon {
  font-size: 34px;
}
.export-title {
  font-size: 15px;
  font-weight: 600;
  margin-top: 6px;
}
.export-desc {
  font-size: 12px;
  line-height: 1.6;
  min-height: 38px;
}
.muted {
  color: #909399;
  font-size: 12px;
}
</style>
