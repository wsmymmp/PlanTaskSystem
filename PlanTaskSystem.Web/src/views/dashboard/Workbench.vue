<template>
  <div class="workbench">
    <!-- 统计卡片 -->
    <el-row :gutter="16" class="mb-16">
      <el-col :xs="12" :sm="12" :md="6" v-for="card in statCards" :key="card.key">
        <div class="card stat-card" :style="{ borderLeftColor: card.color }">
          <div class="stat-info">
            <div class="stat-num" :style="{ color: card.color }">{{ stat[card.key] ?? 0 }}</div>
            <div class="stat-label">{{ card.label }}</div>
          </div>
          <el-icon class="stat-icon" :style="{ color: card.color }">
            <component :is="card.icon" />
          </el-icon>
        </div>
      </el-col>
    </el-row>

    <el-row :gutter="16">
      <!-- 左侧：周历 + 今日任务 -->
      <el-col :xs="24" :md="17">
        <div class="card mb-16">
          <div class="flex-between card-header">
            <span class="card-title">本周日程</span>
            <el-radio-group v-model="weekView" size="small">
              <el-radio-button label="week">周</el-radio-button>
              <el-radio-button label="day">日</el-radio-button>
            </el-radio-group>
          </div>
          <div class="week-grid">
            <div v-for="day in weekDays" :key="day.date" class="week-col">
              <div class="week-col-head">
                <span class="week-day">{{ day.week }}</span>
                <span class="week-date">{{ day.date }}</span>
              </div>
              <div class="week-col-body">
                <div
                  v-for="task in day.tasks"
                  :key="task.id"
                  class="task-block"
                  :class="{ conflict: task.isConflict === 1 }"
                >
                  <div class="task-block-time">{{ formatTime(task.start) }}</div>
                  <div class="task-block-title">{{ task.title }}</div>
                  <div class="task-block-user">{{ task.userName }}</div>
                </div>
                <div v-if="!day.tasks.length" class="empty-day">—</div>
              </div>
            </div>
          </div>
        </div>

        <div class="card">
          <div class="flex-between card-header">
            <span class="card-title">今日任务清单</span>
            <el-tag size="small" type="info">{{ today.length }} 项</el-tag>
          </div>
          <div class="table-scroll">
            <el-table :data="today" size="small" :header-cell-style="{ background: '#f7f8fa' }">
              <el-table-column prop="taskTitle" label="任务标题" min-width="200" />
              <el-table-column label="负责人" width="100">
                <template #default="{ row }">{{ row.userId }}</template>
              </el-table-column>
              <el-table-column label="截止时间" width="160">
                <template #default="{ row }">{{ formatTime(row.endTime) }}</template>
              </el-table-column>
              <el-table-column label="状态" width="100">
                <template #default="{ row }">
                  <el-tag :type="statusMap[row.status].type" size="small">
                    {{ statusMap[row.status].text }}
                  </el-tag>
                </template>
              </el-table-column>
              <el-table-column label="冲突" width="80">
                <template #default="{ row }">
                  <el-tag v-if="row.isTimeConflict === 1" type="danger" size="small">冲突</el-tag>
                  <span v-else class="muted">—</span>
                </template>
              </el-table-column>
            </el-table>
          </div>
        </div>
      </el-col>

      <!-- 右侧：日历 / 时间线 / 提醒 / 标签 -->
      <el-col :xs="24" :md="7">
        <div class="card mb-16">
          <div class="card-header">
            <span class="card-title">日历</span>
            <span class="muted">{{ monthLabel }}</span>
          </div>
          <div class="mini-calendar">
            <div v-for="w in weekHeads" :key="w" class="cal-head">{{ w }}</div>
            <div
              v-for="cell in calendarCells"
              :key="cell.key"
              class="cal-cell"
              :class="{ today: cell.isToday, muted: !cell.inMonth }"
            >
              {{ cell.day }}
            </div>
          </div>
        </div>

        <div class="card mb-16">
          <div class="card-header"><span class="card-title">待处理提醒</span></div>
          <div v-for="item in reminders" :key="item.id" class="remind-item">
            <div class="remind-top">
              <span class="remind-title">{{ item.title }}</span>
              <span class="remind-percent">{{ item.progress }}%</span>
            </div>
            <el-progress :percentage="item.progress" :stroke-width="8" :color="remindColor(item.progress)" />
          </div>
          <div v-if="!reminders.length" class="muted empty">暂无待处理提醒</div>
        </div>

        <div class="card mb-16">
          <div class="card-header"><span class="card-title">标签分类</span></div>
          <el-tag
            v-for="tag in tags"
            :key="tag.id"
            class="tag-item"
            :color="tag.color"
            effect="dark"
            closable
          >
            {{ tag.tagName }}
          </el-tag>
          <div v-if="!tags.length" class="muted empty">暂无标签</div>
        </div>

        <div class="card">
          <div class="card-header"><span class="card-title">最近调整记录</span></div>
          <el-timeline v-if="logs.length" class="log-timeline">
            <el-timeline-item
              v-for="log in logs"
              :key="log.id"
              :timestamp="formatTime(log.operateTime)"
              placement="top"
            >
              <div class="log-title">{{ log.taskName }}</div>
              <div class="log-content">{{ log.changeContent }}</div>
              <div class="log-change">
                <span class="muted">{{ log.oldValue }}</span>
                <el-icon><Right /></el-icon>
                <span>{{ log.newValue }}</span>
              </div>
            </el-timeline-item>
          </el-timeline>
          <div v-else class="muted empty">暂无调整记录</div>
        </div>
      </el-col>
    </el-row>
  </div>
</template>

<script setup>
import { computed, onMounted, ref } from 'vue'
import dayjs from 'dayjs'
import isoWeek from 'dayjs/plugin/isoWeek'
import { getStat, getWeekSchedule, getTodayTask, getChangeLog } from '@/api/dashboard'
import { getTagList } from '@/api/tag'

dayjs.extend(isoWeek)

const stat = ref({ todayTodo: 0, runningTask: 0, overdueTask: 0, conflictTask: 0 })
const weekTasks = ref([])
const today = ref([])
const logs = ref([])
const tags = ref([])
const weekView = ref('week')

const statusMap = {
  0: { text: '待开始', type: 'info' },
  1: { text: '进行中', type: 'primary' },
  2: { text: '已完成', type: 'success' },
  3: { text: '逾期', type: 'danger' }
}

const statCards = [
  { key: 'todayTodo', label: '今日待办', icon: 'Tickets', color: '#409eff' },
  { key: 'runningTask', label: '进行中', icon: 'Loading', color: '#67c23a' },
  { key: 'overdueTask', label: '逾期任务', icon: 'Warning', color: '#f56c6c' },
  { key: 'conflictTask', label: '时间冲突', icon: 'AlarmClock', color: '#e6a23c' }
]

const weekHeads = ['一', '二', '三', '四', '五', '六', '日']

// 本周 7 天（周一起始）
const weekDays = computed(() => {
  const start = dayjs().startOf('isoWeek')
  return Array.from({ length: 7 }, (_, i) => {
    const d = start.add(i, 'day')
    const dayTasks = weekTasks.value.filter((t) => dayjs(t.start).isSame(d, 'day'))
    return {
      date: d.format('MM-DD'),
      week: `周${weekHeads[i]}`,
      tasks: dayTasks
    }
  })
})

const monthLabel = computed(() => dayjs().format('YYYY 年 M 月'))

// 当月日历网格（周一列头）
const calendarCells = computed(() => {
  const now = dayjs()
  const first = now.startOf('month').startOf('isoWeek')
  const cells = []
  for (let i = 0; i < 42; i++) {
    const d = first.add(i, 'day')
    cells.push({
      key: d.format('YYYY-MM-DD'),
      day: d.date(),
      inMonth: d.month() === now.month(),
      isToday: d.isSame(now, 'day')
    })
  }
  return cells
})

// 待处理提醒：取今日任务中未完成的
const reminders = computed(() =>
  today.value
    .filter((t) => t.status !== 2)
    .map((t) => ({ id: t.id, title: t.taskTitle, progress: t.progress || 0 }))
    .slice(0, 4)
)

function remindColor(progress) {
  if (progress >= 80) return '#f56c6c'
  if (progress >= 40) return '#e6a23c'
  return '#67c23a'
}

function formatTime(t) {
  return t ? dayjs(t).format('MM-DD HH:mm') : '—'
}

async function loadData() {
  const start = dayjs().startOf('isoWeek').format('YYYY-MM-DD HH:mm:ss')
  const end = dayjs().endOf('isoWeek').format('YYYY-MM-DD HH:mm:ss')
  const [statRes, weekRes, todayRes, logRes, tagRes] = await Promise.all([
    getStat(),
    getWeekSchedule(start, end),
    getTodayTask(),
    getChangeLog({ pageIndex: 1, pageSize: 8 }),
    getTagList()
  ])
  stat.value = statRes || stat.value
  weekTasks.value = weekRes || []
  today.value = todayRes || []
  logs.value = logRes?.list || []
  tags.value = tagRes || []
}

onMounted(loadData)
</script>

<style scoped>
.stat-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 20px;
  border-left: 4px solid;
}

.stat-num {
  font-size: 28px;
  font-weight: 700;
}

.stat-label {
  color: #909399;
  margin-top: 4px;
}

.stat-icon {
  font-size: 34px;
}

.card-header {
  padding: 16px 16px 12px;
}

.card-title {
  font-weight: 600;
  font-size: 15px;
}

.week-grid {
  display: grid;
  grid-template-columns: repeat(7, 1fr);
  gap: 8px;
  padding: 0 16px 16px;
}

.week-col {
  background: #f7f8fa;
  border-radius: 8px;
  min-height: 180px;
}

.week-col-head {
  padding: 8px;
  text-align: center;
  border-bottom: 1px solid var(--border);
}

.week-day {
  display: block;
  font-weight: 600;
}

.week-date {
  font-size: 12px;
  color: #909399;
}

.week-col-body {
  padding: 6px;
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.task-block {
  background: #ecf5ff;
  border-left: 3px solid var(--primary);
  border-radius: 6px;
  padding: 6px 8px;
  font-size: 12px;
}

.task-block.conflict {
  background: #fef0f0;
  border-left-color: #f56c6c;
}

.task-block-time {
  color: #909399;
  font-size: 11px;
}

.task-block-title {
  margin: 2px 0;
  color: #303133;
}

.task-block-user {
  color: #606266;
}

.empty-day,
.empty {
  text-align: center;
  color: #c0ccda;
  padding: 12px 0;
}

.mini-calendar {
  display: grid;
  grid-template-columns: repeat(7, 1fr);
  gap: 4px;
  padding: 0 16px 16px;
}

.cal-head,
.cal-cell {
  text-align: center;
  font-size: 12px;
  padding: 6px 0;
  border-radius: 6px;
}

.cal-head {
  color: #909399;
}

.cal-cell.today {
  background: var(--primary);
  color: #fff;
}

.remind-item {
  padding: 10px 16px;
}

.remind-top {
  display: flex;
  justify-content: space-between;
  margin-bottom: 6px;
}

.remind-title {
  font-size: 13px;
}

.remind-percent {
  color: #909399;
  font-size: 12px;
}

.tag-item {
  margin: 0 8px 8px 0;
}

.log-timeline {
  padding: 8px 16px 16px;
}

.log-title {
  font-weight: 600;
}

.log-content {
  color: #606266;
  font-size: 13px;
  margin: 2px 0;
}

.log-change {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
}

.muted {
  color: #909399;
}

@media (max-width: 767px) {
  .stat-card {
    padding: 14px;
  }

  .stat-num {
    font-size: 22px;
  }

  .stat-icon {
    font-size: 24px;
  }

  .week-grid {
    overflow-x: auto;
  }

  .week-col {
    min-width: 78px;
  }
}
</style>
