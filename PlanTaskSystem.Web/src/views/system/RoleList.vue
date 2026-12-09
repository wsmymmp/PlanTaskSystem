<template>
  <div class="page-container">
    <div class="card">
      <div class="flex-between mb-16">
        <span class="card-title">角色与菜单权限（RBAC）</span>
        <el-button type="primary" :icon="Plus" @click="openDialog()">新增角色</el-button>
      </div>

      <el-alert
        type="info"
        :closable="false"
        show-icon
        title="内置角色的权限按「菜单码」存放，勾选后对应菜单在左侧导航中可见；账号的角色绑定在「人员管理」里调整。"
        class="mb-16"
      />

      <el-table v-loading="loading" :data="roles" size="small" :header-cell-style="{ background: '#f7f8fa' }">
        <el-table-column prop="name" label="角色名称" width="140" />
        <el-table-column prop="code" label="角色码" width="120">
          <template #default="{ row }"><el-tag size="small">{{ row.code }}</el-tag></template>
        </el-table-column>
        <el-table-column prop="description" label="说明" min-width="180" show-overflow-tooltip />
        <el-table-column label="菜单权限" min-width="320">
          <template #default="{ row }">
            <el-tag v-for="code in row.permissions.slice(0, 12)" :key="code" size="small" class="perm-tag">
              {{ code }}
            </el-tag>
            <span v-if="row.permissions.length > 12" class="muted">等 {{ row.permissions.length }} 项</span>
            <span v-if="!row.permissions.length" class="muted">未分配</span>
          </template>
        </el-table-column>
        <el-table-column prop="userCount" label="人数" width="80" align="center" />
        <el-table-column label="类型" width="90">
          <template #default="{ row }">
            <el-tag :type="row.isBuiltin === 1 ? 'warning' : 'info'" size="small">
              {{ row.isBuiltin === 1 ? '内置' : '自定义' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="150" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" @click="openDialog(row)">配置权限</el-button>
            <el-button v-if="row.isBuiltin !== 1" link type="danger" @click="remove(row)">删除</el-button>
            <span v-else class="muted">—</span>
          </template>
        </el-table-column>
      </el-table>
    </div>

    <el-dialog v-model="dialogVisible" :title="form.id ? '配置角色权限' : '新增角色'" width="720px">
      <el-form :model="form" label-width="90px">
        <el-form-item label="角色码" required>
          <el-input v-model="form.code" maxlength="20" :disabled="builtin" placeholder="例如：auditor" style="width: 220px" />
          <span class="muted tip">自定义角色码同时用于账号绑定</span>
        </el-form-item>
        <el-form-item label="角色名称" required>
          <el-input v-model="form.name" maxlength="20" style="width: 220px" />
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="form.description" maxlength="100" />
        </el-form-item>
        <el-form-item label="排序">
          <el-input-number v-model="form.sort" :min="0" :max="99" />
        </el-form-item>
        <el-form-item label="菜单权限">
          <div class="perm-groups">
            <div v-for="g in groups" :key="g.name" class="perm-group">
              <div class="perm-group-title">
                {{ g.name }}
                <el-checkbox
                  :model-value="g.items.every((i) => form.permissions.includes(i.code))"
                  :indeterminate="g.items.some((i) => form.permissions.includes(i.code)) && !g.items.every((i) => form.permissions.includes(i.code))"
                  size="small"
                  @change="(v) => toggleGroup(g, v)"
                >全选</el-checkbox>
              </div>
              <el-checkbox-group v-model="form.permissions">
                <el-checkbox v-for="item in g.items" :key="item.code" :value="item.code">
                  {{ item.title }}
                </el-checkbox>
              </el-checkbox-group>
            </div>
          </div>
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
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage, ElMessageBox } from 'element-plus'
import { Plus } from '@element-plus/icons-vue'
import { deleteRole, getMenuCatalog, getRoleList, saveRole } from '@/api/role'

const roles = ref([])
const catalog = ref([])
const loading = ref(false)
const dialogVisible = ref(false)
const saving = ref(false)
const builtin = ref(false)

const form = reactive({ id: 0, code: '', name: '', description: '', sort: 10, permissions: [] })

const groups = computed(() => {
  const map = new Map()
  catalog.value.forEach((item) => {
    const name = item.group || '其他'
    if (!map.has(name)) map.set(name, [])
    map.get(name).push(item)
  })
  return [...map.entries()].map(([name, items]) => ({ name, items }))
})

async function loadData() {
  loading.value = true
  try {
    roles.value = await getRoleList()
    if (!catalog.value.length) catalog.value = await getMenuCatalog()
  } finally {
    loading.value = false
  }
}

function openDialog(row) {
  if (row) {
    builtin.value = row.isBuiltin === 1
    Object.assign(form, {
      id: row.id, code: row.code, name: row.name, description: row.description || '',
      sort: row.sort, permissions: [...(row.permissions || [])]
    })
  } else {
    builtin.value = false
    Object.assign(form, { id: 0, code: '', name: '', description: '', sort: 10, permissions: [] })
  }
  dialogVisible.value = true
}

function toggleGroup(group, checked) {
  const codes = group.items.map((i) => i.code)
  if (checked) {
    form.permissions = Array.from(new Set([...form.permissions, ...codes]))
  } else {
    form.permissions = form.permissions.filter((c) => !codes.includes(c))
  }
}

async function submit() {
  if (!form.code.trim() || !form.name.trim()) return ElMessage.warning('角色码与名称不能为空')
  if (!form.permissions.length) return ElMessage.warning('至少勾选一个菜单权限')

  saving.value = true
  try {
    const res = await saveRole({ ...form, permissions: form.permissions })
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
  await ElMessageBox.confirm(`确认删除角色「${row.name}」？`, '提示', { type: 'warning' })
  const res = await deleteRole(row.id)
  ElMessage.success(res?.msg || '已删除')
  await loadData()
}

onMounted(loadData)
</script>

<style scoped>
.card-title {
  font-weight: 600;
}
.perm-tag {
  margin: 0 4px 4px 0;
}
.muted {
  color: #909399;
  font-size: 12px;
}
.tip {
  margin-left: 8px;
}
.perm-groups {
  width: 100%;
  max-height: 360px;
  overflow-y: auto;
  border: 1px solid #ebeef5;
  border-radius: 4px;
  padding: 8px 12px;
}
.perm-group {
  padding: 6px 0;
  border-bottom: 1px dashed #f2f3f5;
}
.perm-group:last-child {
  border-bottom: none;
}
.perm-group-title {
  font-size: 13px;
  font-weight: 600;
  color: #303133;
  margin-bottom: 4px;
  display: flex;
  justify-content: space-between;
  align-items: center;
}
</style>
