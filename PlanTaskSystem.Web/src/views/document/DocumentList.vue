<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <div class="toolbar">
          <el-select v-model="projectId" placeholder="全部项目" clearable style="width: 200px" @change="loadData">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
          <el-checkbox v-model="currentOnly" @change="loadData">只看每个文档的最新版本</el-checkbox>
          <el-button type="primary" :icon="Search" @click="loadData">查询</el-button>
        </div>
        <el-button type="primary" :icon="Upload" @click="openUpload()">上传文档</el-button>
      </div>

      <el-table v-loading="loading" :data="list" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="docName" label="文档名称" min-width="180" show-overflow-tooltip />
        <el-table-column label="版本" width="90">
          <template #default="{ row }">
            <el-tag size="small" :type="row.isCurrent === 1 ? 'success' : 'info'">V{{ row.version }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="fileName" label="文件名" min-width="180" show-overflow-tooltip />
        <el-table-column label="大小" width="90">
          <template #default="{ row }">{{ formatSize(row.fileSize) }}</template>
        </el-table-column>
        <el-table-column prop="projectName" label="项目" min-width="140" show-overflow-tooltip />
        <el-table-column prop="uploadUserName" label="上传人" width="90" />
        <el-table-column prop="createTime" label="上传时间" width="150">
          <template #default="{ row }">{{ (row.createTime || '').replace('T', ' ').slice(0, 16) }}</template>
        </el-table-column>
        <el-table-column prop="remark" label="备注" min-width="160" show-overflow-tooltip />
        <el-table-column label="操作" width="130" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="download(row)">下载</el-button>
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

    <el-dialog v-model="uploadVisible" title="上传文档" width="520px">
      <el-form label-width="90px">
        <el-form-item label="项目" required>
          <el-select v-model="form.projectId" style="width: 100%">
            <el-option v-for="p in projects" :key="p.id" :label="p.projectName" :value="p.id" />
          </el-select>
        </el-form-item>
        <el-form-item label="文档名称" required>
          <el-input v-model="form.docName" maxlength="60" placeholder="同名文档将自动递增版本号" />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="form.remark" type="textarea" :rows="2" maxlength="100" show-word-limit />
        </el-form-item>
        <el-form-item label="选择文件" required>
          <el-upload
            :auto-upload="false"
            :limit="1"
            :on-change="onFileChange"
            :on-remove="() => (form.file = null)"
            drag
            style="width: 100%"
          >
            <el-icon class="el-icon--upload"><UploadFilled /></el-icon>
            <div class="el-upload__text">拖拽文件到此处，或<em>点击选择</em></div>
            <template #tip>
              <div class="muted">支持 doc/docx/xls/xlsx/ppt/pdf/txt/zip/png/jpg 等，单个文件不超过 50MB</div>
            </template>
          </el-upload>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="uploadVisible = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="submit">上传</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup>
import { onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Search, Upload, UploadFilled } from '@element-plus/icons-vue'
import { deleteDocument, downloadDocument, getDocumentPage, uploadDocument } from '@/api/document'
import { getProjectPage } from '@/api/project'

const projects = ref([])
const projectId = ref(null)
const currentOnly = ref(true)
const list = ref([])
const total = ref(0)
const loading = ref(false)
const query = reactive({ pageIndex: 1, pageSize: 10 })

const uploadVisible = ref(false)
const saving = ref(false)
const form = reactive({ projectId: null, docName: '', remark: '', file: null })

function formatSize(size) {
  if (!size) return '0 B'
  if (size < 1024) return size + ' B'
  if (size < 1024 * 1024) return (size / 1024).toFixed(1) + ' KB'
  return (size / 1024 / 1024).toFixed(1) + ' MB'
}

async function loadOptions() {
  const res = await getProjectPage({ pageIndex: 1, pageSize: 100 })
  projects.value = res?.list || []
  if (!projectId.value && projects.value.length) projectId.value = projects.value[0].id
  await loadData()
}

async function loadData() {
  loading.value = true
  try {
    const res = await getDocumentPage({ ...query, projectId: projectId.value, currentOnly: currentOnly.value })
    list.value = res?.list || []
    total.value = res?.total || 0
  } finally {
    loading.value = false
  }
}

function openUpload() {
  form.projectId = projectId.value || projects.value[0]?.id || null
  form.docName = ''
  form.remark = ''
  form.file = null
  uploadVisible.value = true
}

function onFileChange(file) {
  form.file = file.raw
  if (!form.docName && file.name) {
    form.docName = file.name.replace(/\.[^.]+$/, '')
  }
}

async function submit() {
  if (!form.projectId) return ElMessage.warning('请选择项目')
  if (!form.docName.trim()) return ElMessage.warning('请填写文档名称')
  if (!form.file) return ElMessage.warning('请选择文件')
  if (form.file.size > 50 * 1024 * 1024) return ElMessage.warning('文件不能超过 50MB')

  const fd = new FormData()
  fd.append('projectId', form.projectId)
  fd.append('docName', form.docName.trim())
  fd.append('remark', form.remark)
  fd.append('file', form.file)

  saving.value = true
  try {
    const res = await uploadDocument(fd)
    ElMessage.success(res?.msg || '上传成功')
    uploadVisible.value = false
    await loadData()
  } catch (e) {
    ElMessage.error(e?.message || '上传失败')
  } finally {
    saving.value = false
  }
}

async function download(row) {
  const blob = await downloadDocument(row.id)
  if (!(blob instanceof Blob)) {
    ElMessage.error(blob?.msg || '下载失败')
    return
  }
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = row.fileName
  document.body.appendChild(link)
  link.click()
  document.body.removeChild(link)
  URL.revokeObjectURL(link.href)
}

async function remove(row) {
  await ElMessageBox.confirm(`确认删除「${row.docName} V${row.version}」？`, '提示', { type: 'warning' })
  const res = await deleteDocument(row.id)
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
.muted {
  color: #909399;
  font-size: 12px;
}
</style>
