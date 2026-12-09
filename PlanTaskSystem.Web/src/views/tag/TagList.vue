<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <span class="muted">共 {{ list.length }} 个标签</span>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增标签</el-button>
      </div>

      <el-row :gutter="16">
        <el-col :xs="12" :sm="8" :md="8" v-for="tag in list" :key="tag.id" class="tag-col">
          <div class="tag-card">
            <el-tag :color="tag.color" effect="dark" size="large">{{ tag.tagName }}</el-tag>
            <span class="tag-type muted">{{ tag.tagType || '未分类' }}</span>
            <div class="tag-actions">
              <el-button link type="primary" @click="openDialog(tag)">编辑</el-button>
              <el-button link type="danger" @click="onDelete(tag)">删除</el-button>
            </div>
          </div>
        </el-col>
      </el-row>
    </div>

    <el-dialog v-model="dialogVisible" :title="form.id ? '编辑标签' : '新增标签'" width="440px">
      <el-form ref="formRef" :model="form" :rules="rules" label-width="80px">
        <el-form-item label="标签名称" prop="tagName">
          <el-input v-model="form.tagName" placeholder="请输入标签名称" />
        </el-form-item>
        <el-form-item label="分类">
          <el-input v-model="form.tagType" placeholder="如：客户相关 / 会议相关" />
        </el-form-item>
        <el-form-item label="颜色">
          <el-color-picker v-model="form.color" />
          <span class="muted color-preview">{{ form.color }}</span>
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
import { Plus } from '@element-plus/icons-vue'
import { getTagList, saveTag, deleteTag } from '@/api/tag'

const list = ref([])
const saving = ref(false)
const dialogVisible = ref(false)
const formRef = ref()
const form = reactive({ id: 0, tagName: '', color: '#409eff', tagType: '' })
const rules = { tagName: [{ required: true, message: '请输入标签名称', trigger: 'blur' }] }

async function loadData() {
  list.value = (await getTagList()) || []
}

function openDialog(tag) {
  if (tag) {
    Object.assign(form, { id: tag.id, tagName: tag.tagName, color: tag.color, tagType: tag.tagType })
  } else {
    Object.assign(form, { id: 0, tagName: '', color: '#409eff', tagType: '' })
  }
  dialogVisible.value = true
}

async function onSave() {
  await formRef.value.validate()
  saving.value = true
  try {
    await saveTag(form)
    ElMessage.success('保存成功')
    dialogVisible.value = false
    loadData()
  } finally {
    saving.value = false
  }
}

async function onDelete(tag) {
  await ElMessageBox.confirm(`确认删除标签「${tag.tagName}」？`, '提示', { type: 'warning' })
  await deleteTag(tag.id)
  ElMessage.success('删除成功')
  loadData()
}

onMounted(loadData)
</script>

<style scoped>
.tag-col {
  margin-bottom: 16px;
}

.tag-card {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px;
  border: 1px solid var(--border);
  border-radius: 10px;
}

.tag-type {
  flex: 1;
  font-size: 13px;
}

.tag-actions {
  display: flex;
  gap: 4px;
}

.color-preview {
  margin-left: 10px;
  font-size: 12px;
}

.muted {
  color: #909399;
}
</style>
