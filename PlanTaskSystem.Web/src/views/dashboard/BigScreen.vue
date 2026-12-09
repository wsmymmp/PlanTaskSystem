<template>
  <div class="screen">
    <div class="screen-header">
      <h2>项目汇总大屏</h2>
      <span class="time">{{ now }}</span>
    </div>

    <div class="cards">
      <div class="stat-card card" v-for="c in cards" :key="c.label">
        <div class="stat-num" :style="{ color: c.color }">{{ c.value }}</div>
        <div class="stat-label">{{ c.label }}</div>
      </div>
    </div>

    <div class="charts">
      <div class="chart-box card">
        <div class="chart-title">任务状态分布</div>
        <div ref="taskPieRef" class="chart" />
      </div>
      <div class="chart-box card">
        <div class="chart-title">变更单状态统计</div>
        <div ref="changeBarRef" class="chart" />
      </div>
    </div>

    <div class="chart-box card wide">
      <div class="chart-title">近期项目进度</div>
      <div ref="projBarRef" class="chart tall" />
    </div>
  </div>
</template>

<script setup>
import { computed, onMounted, onBeforeUnmount, ref } from 'vue'
import * as echarts from 'echarts'
import dayjs from 'dayjs'
import { getBoardSummary } from '@/api/stat'

const now = ref(dayjs().format('YYYY-MM-DD HH:mm:ss'))
const summary = ref(null)

const taskPieRef = ref()
const changeBarRef = ref()
const projBarRef = ref()

let taskPie = null
let changeBar = null
let projBar = null

const projectStatusMap = {
  0: '未开始',
  1: '进行中',
  2: '已完成',
  3: '暂停'
}

const cards = computed(() => {
  const s = summary.value
  return [
    { label: '项目总数', value: s?.projectCount ?? 0, color: '#409eff' },
    { label: '进行中项目', value: s?.runningProject ?? 0, color: '#67c23a' },
    { label: '已完成项目', value: s?.finishedProject ?? 0, color: '#909399' },
    { label: '时间冲突任务', value: s?.conflictTask ?? 0, color: '#f56c6c' }
  ]
})

function renderTaskPie() {
  const groups = summary.value?.taskGroups || []
  taskPie.setOption({
    tooltip: { trigger: 'item' },
    legend: { bottom: 0 },
    color: ['#909399', '#409eff', '#67c23a', '#f56c6c'],
    series: [
      {
        type: 'pie',
        radius: ['40%', '65%'],
        center: ['50%', '45%'],
        label: { formatter: '{b}\n{c}' },
        data: groups.map((g) => ({ name: g.name, value: g.count }))
      }
    ]
  })
}

function renderChangeBar() {
  const groups = summary.value?.changeGroups || []
  changeBar.setOption({
    tooltip: { trigger: 'axis' },
    grid: { left: 40, right: 20, top: 20, bottom: 30 },
    xAxis: { type: 'category', data: groups.map((g) => g.name) },
    yAxis: { type: 'value', minInterval: 1 },
    series: [
      {
        type: 'bar',
        barWidth: 36,
        data: groups.map((g) => g.count),
        itemStyle: { color: '#409eff', borderRadius: [4, 4, 0, 0] }
      }
    ]
  })
}

function renderProjBar() {
  const list = summary.value?.recentProjects || []
  projBar.setOption({
    tooltip: { trigger: 'axis', axisPointer: { type: 'shadow' } },
    grid: { left: 120, right: 40, top: 10, bottom: 20 },
    xAxis: { type: 'value', max: 100 },
    yAxis: {
      type: 'category',
      inverse: true,
      data: list.map((p) => p.projectName)
    },
    series: [
      {
        type: 'bar',
        barWidth: 16,
        data: list.map((p) => p.progress),
        itemStyle: { color: '#67c23a', borderRadius: [0, 4, 4, 0] },
        label: { show: true, position: 'right', formatter: '{c}%' }
      }
    ]
  })
}

function renderAll() {
  if (!summary.value) return
  renderTaskPie()
  renderChangeBar()
  renderProjBar()
}

function onResize() {
  taskPie?.resize()
  changeBar?.resize()
  projBar?.resize()
}

async function loadData() {
  const res = await getBoardSummary()
  summary.value = res
  renderAll()
}

onMounted(() => {
  taskPie = echarts.init(taskPieRef.value)
  changeBar = echarts.init(changeBarRef.value)
  projBar = echarts.init(projBarRef.value)
  loadData()
  window.addEventListener('resize', onResize)
})

onBeforeUnmount(() => {
  window.removeEventListener('resize', onResize)
  taskPie?.dispose()
  changeBar?.dispose()
  projBar?.dispose()
})
</script>

<style scoped>
.screen {
  padding: 16px;
}

.screen-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
}

.screen-header h2 {
  margin: 0;
  font-size: 20px;
}

.time {
  color: #909399;
}

.cards {
  display: grid;
  grid-template-columns: repeat(4, 1fr);
  gap: 16px;
  margin-bottom: 16px;
}

.stat-card {
  padding: 20px;
  text-align: center;
}

.stat-num {
  font-size: 30px;
  font-weight: 700;
}

.stat-label {
  margin-top: 6px;
  color: #606266;
}

.charts {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 16px;
  margin-bottom: 16px;
}

.chart-box {
  padding: 16px;
}

.chart-box.wide {
  margin-bottom: 0;
}

.chart-title {
  font-weight: 600;
  margin-bottom: 12px;
}

.chart {
  height: 280px;
}

.chart.tall {
  height: 300px;
}

@media (max-width: 900px) {
  .cards {
    grid-template-columns: repeat(2, 1fr);
  }

  .charts {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 600px) {
  .cards {
    grid-template-columns: 1fr;
  }

  .chart {
    height: 240px;
  }

  .chart.tall {
    height: 260px;
  }

  .screen-header h2 {
    font-size: 17px;
  }
}
</style>
