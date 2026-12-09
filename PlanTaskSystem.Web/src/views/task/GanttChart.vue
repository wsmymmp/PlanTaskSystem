<template>
  <div class="page-container">
    <div class="card mb-16">
      <div class="flex-between">
        <div class="toolbar">
          <el-select v-model="projectId" placeholder="选择项目" clearable style="width: 220px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-radio-group v-model="zoom" size="small">
            <el-radio-button :label="20">紧凑</el-radio-button>
            <el-radio-button :label="28">标准</el-radio-button>
            <el-radio-button :label="40">宽松</el-radio-button>
          </el-radio-group>
          <el-button :icon="Refresh" @click="loadData">刷新</el-button>
        </div>
        <div class="legend">
          <span><i class="dot running"></i>进行中</span>
          <span><i class="dot done"></i>已完成</span>
          <span><i class="dot wait"></i>待开始</span>
          <span><i class="dot critical"></i>关键路径</span>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="flex-between mb-16">
        <span class="card-title">任务甘特图（依赖连线 · 关键路径）</span>
        <el-tag v-if="criticalCount" type="danger" size="small">关键路径 {{ criticalCount }} 项</el-tag>
      </div>

      <el-empty v-if="!loading && !tasks.length" description="当前没有带时间的任务，先到「任务日程」新建任务" />

      <div v-else v-loading="loading" class="gantt">
        <div class="gantt-left">
          <div class="gantt-left-head">任务 / 负责人</div>
          <div v-for="t in tasks" :key="t.id" class="gantt-left-row">
            <div class="row-title">
              <span v-if="t.isCritical" class="star">★</span>{{ t.taskTitle }}
            </div>
            <div class="row-meta">
              {{ t.userName }}
              <span v-if="t.milestoneName" class="ms">· {{ t.milestoneName }}</span>
            </div>
          </div>
        </div>

        <div class="gantt-right">
          <div class="gantt-head" :style="{ width: totalWidth + 'px' }">
            <div
              v-for="d in days"
              :key="d.key"
              class="gantt-day"
              :class="{ today: d.isToday, first: d.isFirst }"
              :style="{ width: zoom + 'px' }"
            >
              <span class="day-num">{{ d.day }}</span>
              <span v-if="d.monthLabel" class="month">{{ d.monthLabel }}</span>
            </div>
          </div>

          <div class="gantt-canvas" :style="{ width: totalWidth + 'px', height: canvasHeight + 'px' }">
            <div class="grid-lines" :style="gridStyle"></div>            <div
              v-for="(t, index) in tasks"
              :key="t.id"
              class="bar"
              :class="barClass(t)"
              :style="barStyle(t, index)"
              :title="`${t.taskTitle}\n${t.startTime} ~ ${t.endTime}\n进度 ${t.progress}%`"
            >
              <span class="bar-progress" :style="{ width: t.progress + '%' }"></span>
              <span class="bar-text">{{ t.progress }}%</span>
            </div>

            <svg class="gantt-links" :width="totalWidth" :height="canvasHeight">
              <polyline
                v-for="link in links"
                :key="link.key"
                :points="link.points"
                :class="['dep-line', { critical: link.critical }]"
              />
            </svg>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import { Refresh } from '@element-plus/icons-vue'
import dayjs from 'dayjs'
import { getGantt } from '@/api/gantt'
import { getProjectPage } from '@/api/project'

const ROW_HEIGHT = 38
const projectId = ref(null)
const projects = ref([])
const tasks = ref([])
const rangeStart = ref(null)
const rangeEnd = ref(null)
const loading = ref(false)
const zoom = ref(28)

const criticalCount = computed(() => tasks.value.filter((t) => t.isCritical).length)

const startDate = computed(() => (rangeStart.value ? dayjs(rangeStart.value).startOf('day') : dayjs().startOf('day')))

const totalDays = computed(() => {
  if (!rangeEnd.value) return 30
  return Math.max(dayjs(rangeEnd.value).diff(startDate.value, 'day'), 1)
})

const totalWidth = computed(() => totalDays.value * zoom.value)

const days = computed(() => {
  const list = []
  for (let i = 0; i < totalDays.value; i++) {
    const d = startDate.value.add(i, 'day')
    list.push({
      key: d.format('YYYY-MM-DD'),
      day: d.format('DD'),
      isToday: d.isSame(dayjs(), 'day'),
      isFirst: d.date() === 1,
      monthLabel: d.date() === 1 || i === 0 ? d.format('MM月') : ''
    })
  }
  return list
})

const canvasHeight = computed(() => Math.max(tasks.value.length * ROW_HEIGHT, 60))

// 逐日竖线 + 逐行横线，避免在 CSS 里做动态渐变计算
const gridStyle = computed(() => ({
  backgroundImage: `repeating-linear-gradient(to right, transparent 0, transparent ${zoom.value - 1}px, #f2f3f5 ${zoom.value - 1}px, #f2f3f5 ${zoom.value}px), repeating-linear-gradient(to bottom, transparent 0, transparent ${ROW_HEIGHT - 1}px, #f7f8fa ${ROW_HEIGHT - 1}px, #f7f8fa ${ROW_HEIGHT}px)`
}))

function offsetDays(date) {
  return dayjs(date).startOf('day').diff(startDate.value, 'day')
}

function durationDays(t) {
  return Math.max(dayjs(t.endTime).diff(dayjs(t.startTime), 'day', true), 0.5)
}

function barStyle(t, index) {
  return {
    left: offsetDays(t.startTime) * zoom.value + 'px',
    width: Math.max(durationDays(t) * zoom.value, 14) + 'px',
    top: index * ROW_HEIGHT + 8 + 'px'
  }
}

function barClass(t) {
  return {
    critical: t.isCritical,
    done: t.status === 2,
    running: t.status === 1,
    overdue: t.status === 3
  }
}

// 依赖连线：从被依赖任务条右端，连到当前任务条左端（折线）
const links = computed(() => {
  const indexMap = new Map(tasks.value.map((t, i) => [t.id, i]))
  const map = new Map(tasks.value.map((t) => [t.id, t]))
  const list = []

  tasks.value.forEach((t) => {
    ;(t.predecessorIds || []).forEach((predId) => {
      if (!indexMap.has(predId)) return
      const pred = map.get(predId)
      const predIndex = indexMap.get(predId)
      const x1 = offsetDays(pred.startTime) * zoom.value + Math.max(durationDays(pred) * zoom.value, 14)
      const y1 = predIndex * ROW_HEIGHT + ROW_HEIGHT / 2
      const x2 = offsetDays(t.startTime) * zoom.value
      const y2 = indexMap.get(t.id) * ROW_HEIGHT + ROW_HEIGHT / 2
      const midX = x1 + 8

      list.push({
        key: `${predId}-${t.id}`,
        critical: pred.isCritical && t.isCritical,
        points: `${x1},${y1} ${midX},${y1} ${midX},${y2} ${x2},${y2}`
      })
    })
  })

  return list
})

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  if (!projectId.value && projects.value.length) projectId.value = projects.value[0].id
}

async function loadData() {
  loading.value = true
  try {
    const res = await getGantt(projectId.value || undefined)
    tasks.value = res?.tasks || []
    rangeStart.value = res?.rangeStart || null
    rangeEnd.value = res?.rangeEnd || null
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  await loadOptions()
  await loadData()
})
</script>

<style scoped>
.toolbar {
  display: flex;
  gap: 10px;
  align-items: center;
  flex-wrap: wrap;
}

.legend {
  display: flex;
  gap: 14px;
  font-size: 12px;
  color: #606266;
  align-items: center;
}

.dot {
  display: inline-block;
  width: 10px;
  height: 10px;
  border-radius: 2px;
  margin-right: 4px;
}

.dot.running {
  background: #409eff;
}

.dot.done {
  background: #67c23a;
}

.dot.wait {
  background: #909399;
}

.dot.critical {
  background: #f56c6c;
}

.gantt {
  display: flex;
  border: 1px solid #ebeef5;
  border-radius: 4px;
  overflow: hidden;
  min-height: 180px;
}

.gantt-left {
  width: 240px;
  flex: 0 0 240px;
  border-right: 1px solid #ebeef5;
  background: #fafafa;
}

.gantt-left-head {
  height: 40px;
  line-height: 40px;
  padding: 0 12px;
  font-weight: 600;
  font-size: 13px;
  border-bottom: 1px solid #ebeef5;
}

.gantt-left-row {
  height: 38px;
  padding: 4px 12px;
  border-bottom: 1px dashed #ebeef5;
  overflow: hidden;
}

.row-title {
  font-size: 13px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.row-meta {
  font-size: 11px;
  color: #909399;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.star {
  color: #f56c6c;
  margin-right: 2px;
}

.ms {
  color: #b88230;
}

.gantt-right {
  flex: 1;
  overflow-x: auto;
}

.gantt-head {
  display: flex;
  height: 40px;
  border-bottom: 1px solid #ebeef5;
  background: #fff;
}

.gantt-day {
  position: relative;
  flex: 0 0 auto;
  border-right: 1px solid #f2f3f5;
  text-align: center;
  font-size: 11px;
  color: #909399;
  padding-top: 4px;
  box-sizing: border-box;
}

.gantt-day.today {
  background: #ecf5ff;
  color: #409eff;
}

.gantt-day .month {
  display: block;
  font-size: 10px;
  color: #c0c4cc;
}

.gantt-canvas {
  position: relative;
}

.grid-lines {
  position: absolute;
  inset: 0;
  pointer-events: none;
}

.bar {
  position: absolute;
  height: 22px;
  border-radius: 3px;
  background: #909399;
  color: #fff;
  font-size: 11px;
  display: flex;
  align-items: center;
  overflow: hidden;
  cursor: default;
  box-shadow: 0 1px 2px rgba(0, 0, 0, 0.08);
}

.bar.running {
  background: #409eff;
}

.bar.done {
  background: #67c23a;
}

.bar.overdue {
  background: #e6a23c;
}

.bar.critical {
  outline: 2px solid #f56c6c;
}

.bar-progress {
  position: absolute;
  left: 0;
  top: 0;
  bottom: 0;
  background: rgba(255, 255, 255, 0.28);
}

.bar-text {
  position: relative;
  padding: 0 6px;
  white-space: nowrap;
}

.gantt-links {
  position: absolute;
  left: 0;
  top: 0;
  pointer-events: none;
}

.dep-line {
  fill: none;
  stroke: #c0c4cc;
  stroke-width: 1.2;
}

.dep-line.critical {
  stroke: #f56c6c;
  stroke-width: 1.8;
}

.card-title {
  font-weight: 600;
  font-size: 14px;
}
</style>
