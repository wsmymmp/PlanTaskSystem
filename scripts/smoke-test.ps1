# PlanTaskSystem 冒烟测试（17 模块版）
# 用法：pwsh ./scripts/smoke-test.ps1
# 说明：默认连接已在运行的 http://127.0.0.1:5000；加 -StartApi 可自动拉起进程（使用全新 SQLite 库）。
#      覆盖：健康检查 / 三角色登录 / 项目 / 甘特图关键路径 / 里程碑 / 批次 / 工时填报→审批→成本回写 /
#            预算汇总 / 风险台账与越权 / 文档上传版本递增与下载 / 角色菜单 / 审计 / 通知 / 4 张 xlsx 导出。

param(
    [string]$BaseUrl = "http://127.0.0.1:5000",
    [switch]$StartApi
)

$ErrorActionPreference = "Stop"
$passed = 0
$failed = 0
$proc = $null

if ($StartApi) {
    $apiRoot = Join-Path $PSScriptRoot '..\PlanTaskSystem.Api'
    $dll = Join-Path $apiRoot 'bin\Debug\net10.0\PlanTaskSystem.Api.dll'
    if (-not (Test-Path $dll)) {
        Write-Host "未找到 $dll，请先执行 dotnet build。" -ForegroundColor Yellow
        exit 1
    }

    Get-ChildItem -Path $apiRoot -Filter 'plantask.db*' -File | Remove-Item -Force -ErrorAction SilentlyContinue

    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
    if (-not $dotnet) {
        $candidates = @("$env:ProgramFiles\dotnet\dotnet.exe", "${env:ProgramFiles(x86)}\dotnet\dotnet.exe")
        $dotnet = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    if (-not $dotnet) { throw '找不到 dotnet.exe，请安装 .NET SDK' }

    $proc = Start-Process -FilePath $dotnet -ArgumentList "`"$dll`"", '--urls', $BaseUrl `
        -WorkingDirectory $apiRoot -PassThru -WindowStyle Hidden
    Write-Host "后端进程 PID=$($proc.Id)，等待就绪..."
    for ($i = 0; $i -lt 40; $i++) {
        Start-Sleep -Milliseconds 500
        try {
            $ping = Invoke-RestMethod -Uri "$BaseUrl/api/health" -TimeoutSec 3
            if ($ping) { break }
        } catch { }
    }
}

$client = [System.Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds(60)

function New-JsonContent($obj) {
    $json = $obj | ConvertTo-Json -Depth 10 -Compress
    return [System.Net.Http.StringContent]::new($json, [System.Text.Encoding]::UTF8, "application/json")
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        [string]$Token = "",
        $Body = $null,
        [System.Net.Http.HttpContent]$Content = $null
    )
    $req = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($Method), "$BaseUrl$Path")
    if ($Token) { $req.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new("Bearer", $Token) }
    if ($Content) { $req.Content = $Content }
    elseif ($Body) { $req.Content = New-JsonContent $Body }

    $resp = $client.SendAsync($req).GetAwaiter().GetResult()
    $bytes = $resp.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $text = ""
    if ($resp.Content.Headers.ContentType -and $resp.Content.Headers.ContentType.MediaType -like "*json*") {
        $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    }
    $json = $null
    if ($text) { try { $json = $text | ConvertFrom-Json -Depth 20 } catch { } }
    return [pscustomobject]@{ Status = [int]$resp.StatusCode; Json = $json; Text = $text; Bytes = $bytes }
}

function Check {
    param([string]$Name, [bool]$Ok, [string]$Detail = "")
    if ($Ok) {
        $script:passed++
        Write-Host ("  [PASS] {0} {1}" -f $Name, $Detail) -ForegroundColor Green
    } else {
        $script:failed++
        Write-Host ("  [FAIL] {0} {1}" -f $Name, $Detail) -ForegroundColor Red
    }
}

function Get-Token($userName, $password) {
    $r = Invoke-Api -Method POST -Path "/api/auth/login" -Body @{ userName = $userName; password = $password }
    if ($r.Status -eq 200 -and $r.Json.success) { return $r.Json.data.token }
    throw "登录失败：$userName -> $($r.Text)"
}

try {
    Write-Host "== 1. 认证与基础 ==" -ForegroundColor Cyan
    $health = Invoke-Api -Method GET -Path "/api/health"
    Check "健康检查" ($health.Status -eq 200) "HTTP $($health.Status)"

    $admin = Get-Token "admin" "admin123"
    $manager = Get-Token "manager" "manager123"
    $member = Get-Token "member" "member123"
    Check "三角色登录" ([bool]($admin -and $manager -and $member))

    $profile = Invoke-Api -Method GET -Path "/api/auth/profile" -Token $member
    $memberId = $profile.Json.data.userId
    Check "个人信息（含角色）" ($profile.Status -eq 200 -and $profile.Json.data.roleCode -eq "member")

    $projects = Invoke-Api -Method GET -Path "/api/project/page?pageIndex=1&pageSize=100" -Token $manager
    Check "项目分页" ($projects.Status -eq 200 -and $projects.Json.data.total -ge 2) "共 $($projects.Json.data.total) 个"
    $projectId = $projects.Json.data.list[0].id

    Write-Host "== 2. 甘特图 / 里程碑 / 批次 ==" -ForegroundColor Cyan
    $gantt = Invoke-Api -Method GET -Path "/api/gantt?projectId=$projectId" -Token $manager
    $ganttTasks = @($gantt.Json.data.tasks)
    $criticalCount = @($ganttTasks | Where-Object { $_.isCritical }).Count
    $linkCount = @($ganttTasks | Where-Object { @($_.predecessorIds).Count -gt 0 }).Count
    Check "甘特图返回任务" ($gantt.Status -eq 200 -and $ganttTasks.Count -ge 4) "任务 $($ganttTasks.Count) 个"
    Check "关键路径识别" ($criticalCount -ge 1) "关键任务 $criticalCount 个"
    Check "依赖关系返回" ($linkCount -ge 2) "有前置任务 $linkCount 个"

    $ms = Invoke-Api -Method GET -Path "/api/milestone/page?pageIndex=1&pageSize=10&projectId=$projectId" -Token $member
    Check "里程碑列表" ($ms.Status -eq 200 -and $ms.Json.data.total -ge 3) "共 $($ms.Json.data.total) 个"

    $msSave = Invoke-Api -Method POST -Path "/api/milestone/save" -Token $manager -Body @{
        id = 0; projectId = $projectId; name = "冒烟-阶段评审"
        planDate = (Get-Date).AddDays(5).ToString("yyyy-MM-dd HH:mm:ss")
        status = 1; ownerUserId = $ms.Json.data.list[0].ownerUserId; remark = "冒烟测试"
    }
    Check "新增里程碑" ($msSave.Status -eq 200 -and $msSave.Json.success) $msSave.Json.msg

    $batchNo = "SMOKE-" + (Get-Date).ToString("MMddHHmmss")
    $batch = Invoke-Api -Method POST -Path "/api/batch/save" -Token $manager -Body @{
        id = 0; projectId = $projectId; batchNo = $batchNo; planQty = 20; doneQty = 5
        startDate = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
        endDate = (Get-Date).AddDays(7).ToString("yyyy-MM-dd HH:mm:ss"); status = 1; remark = "冒烟"
    }
    Check "新增批次" ($batch.Status -eq 200 -and $batch.Json.success) $batch.Json.msg
    $batchPage = Invoke-Api -Method GET -Path "/api/batch/page?pageIndex=1&pageSize=10&projectId=$projectId" -Token $member
    Check "批次完成率计算" ($batchPage.Status -eq 200 -and $batchPage.Json.data.list[0].progress -gt 0) "完成率 $($batchPage.Json.data.list[0].progress)%"

    Write-Host "== 3. 工时填报 / 审批 / 成本回写 ==" -ForegroundColor Cyan
    $tasks = Invoke-Api -Method GET -Path "/api/task/board?projectId=$projectId" -Token $member
    $taskId = $tasks.Json.data[0].id

    $before = Invoke-Api -Method GET -Path "/api/worklog/stat?projectId=$projectId" -Token $manager
    $costBefore = [double]$before.Json.data.laborCost

    $wl = Invoke-Api -Method POST -Path "/api/worklog/save" -Token $member -Body @{
        id = 0; taskId = $taskId; projectId = $projectId
        workDate = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss"); hours = 3; content = "冒烟测试工时"
    }
    Check "填报工时" ($wl.Status -eq 200 -and $wl.Json.success) $wl.Json.msg

    $wlList = Invoke-Api -Method GET -Path "/api/worklog/page?pageIndex=1&pageSize=10&status=0&projectId=$projectId" -Token $manager
    $newLogId = $wlList.Json.data.list[0].id
    Check "待审批工时可见" ($wlList.Status -eq 200 -and $wlList.Json.data.total -ge 1) "待批 $($wlList.Json.data.total) 条"

    $audit = Invoke-Api -Method POST -Path "/api/worklog/audit" -Token $manager -Body @{ id = $newLogId; pass = $true; remark = "冒烟通过" }
    Check "审批通过" ($audit.Status -eq 200 -and $audit.Json.success) $audit.Json.msg

    $after = Invoke-Api -Method GET -Path "/api/worklog/stat?projectId=$projectId" -Token $manager
    $costAfter = [double]$after.Json.data.laborCost
    Check "人力成本随审批回写" ($costAfter -gt $costBefore) "审批前 $costBefore 元 → 审批后 $costAfter 元"

    $budget = Invoke-Api -Method GET -Path "/api/budget/summary?projectId=$projectId" -Token $manager
    $labor = @($budget.Json.data.items | Where-Object { $_.category -eq "人力" })[0]
    Check "预算汇总含人工成本" ($budget.Status -eq 200 -and [double]$labor.actualAmount -gt 0) "人力实际 $($labor.actualAmount) 元"

    $wlStat = Invoke-Api -Method GET -Path "/api/worklog/stat?projectId=$projectId" -Token $member
    Check "工时按人统计" (@($wlStat.Json.data.byUser).Count -ge 1) "人数 $(@($wlStat.Json.data.byUser).Count)"

    Write-Host "== 4. 风险台账 ==" -ForegroundColor Cyan
    $riskSave = Invoke-Api -Method POST -Path "/api/risk/save" -Token $manager -Body @{
        id = 0; projectId = $projectId; title = "冒烟-供应商交付延迟"; category = "进度"
        probability = 4; impact = 4; ownerUserId = $memberId; status = 1; mitigation = "备选供应商"
    }
    Check "登记风险" ($riskSave.Status -eq 200 -and $riskSave.Json.success) $riskSave.Json.msg
    $riskPage = Invoke-Api -Method GET -Path "/api/risk/page?pageIndex=1&pageSize=10&projectId=$projectId" -Token $member
    $severe = @($riskPage.Json.data.list | Where-Object { $_.level -ge 16 }).Count
    Check "风险等级计算" ($riskPage.Status -eq 200 -and $severe -ge 1) "严重风险 $severe 条"

    $memberRisk = Invoke-Api -Method POST -Path "/api/risk/save" -Token $member -Body @{
        id = 0; projectId = $projectId; title = "越权登记"; probability = 1; impact = 1; ownerUserId = $memberId; status = 0
    }
    Check "成员登记风险应 403" ($memberRisk.Status -eq 403) "HTTP $($memberRisk.Status)"

    Write-Host "== 5. 文档库版本管理 ==" -ForegroundColor Cyan
    $tmpFile = Join-Path $env:TEMP "smoke-doc-$(Get-Random).txt"
    Set-Content -LiteralPath $tmpFile -Value "冒烟测试文档内容" -Encoding UTF8

    function Upload-Doc($token, $docName) {
        $mp = [System.Net.Http.MultipartFormDataContent]::new()
        $mp.Add([System.Net.Http.StringContent]::new([string]$projectId), "projectId")
        $mp.Add([System.Net.Http.StringContent]::new($docName), "docName")
        $mp.Add([System.Net.Http.StringContent]::new("冒烟上传"), "remark")
        $stream = [System.IO.File]::OpenRead($tmpFile)
        $fileContent = [System.Net.Http.StreamContent]::new($stream)
        $fileContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("text/plain")
        $mp.Add($fileContent, "file", [System.IO.Path]::GetFileName($tmpFile))
        return Invoke-Api -Method POST -Path "/api/document/upload" -Token $token -Content $mp
    }

    $up1 = Upload-Doc $member "冒烟文档"
    Check "上传文档 V1" ($up1.Status -eq 200 -and $up1.Json.success) $up1.Json.msg
    $up2 = Upload-Doc $member "冒烟文档"
    Check "同名文档自动升版本" ($up2.Status -eq 200 -and $up2.Json.success) $up2.Json.msg

    $docPage = Invoke-Api -Method GET -Path "/api/document/page?pageIndex=1&pageSize=10&projectId=$projectId&currentOnly=true" -Token $member
    $current = @($docPage.Json.data.list | Where-Object { $_.docName -eq "冒烟文档" })[0]
    Check "只保留一个当前版本" ($current.version -eq 2 -and $current.isCurrent -eq 1) "当前 V$($current.version)"

    $down = Invoke-Api -Method GET -Path "/api/document/download/$($current.id)" -Token $member
    Check "下载文档" ($down.Status -eq 200 -and $down.Bytes.Length -gt 0) "$($down.Bytes.Length) 字节"

    Write-Host "== 6. 角色菜单 / 审计 / 通知 ==" -ForegroundColor Cyan
    $roles = Invoke-Api -Method GET -Path "/api/role/list" -Token $admin
    Check "角色列表" ($roles.Status -eq 200 -and @($roles.Json.data).Count -ge 3) "角色 $(@($roles.Json.data).Count) 个"

    $catalog = Invoke-Api -Method GET -Path "/api/role/menus/catalog" -Token $admin
    Check "菜单权限目录" ($catalog.Status -eq 200 -and @($catalog.Json.data).Count -ge 20) "菜单 $(@($catalog.Json.data).Count) 项"

    $myMenus = Invoke-Api -Method GET -Path "/api/role/menus/my" -Token $member
    Check "成员菜单权限" ($myMenus.Status -eq 200 -and @($myMenus.Json.data.menus).Count -ge 10) "可见菜单 $(@($myMenus.Json.data.menus).Count) 项"

    $memberRole = Invoke-Api -Method POST -Path "/api/role/save" -Token $member -Body @{
        id = 0; code = "hack"; name = "越权"; permissions = @("dashboard"); sort = 9
    }
    Check "成员改角色应 403" ($memberRole.Status -eq 403) "HTTP $($memberRole.Status)"

    $auditPage = Invoke-Api -Method GET -Path "/api/audit/page?pageIndex=1&pageSize=10" -Token $admin
    Check "审计日志已记录写操作" ($auditPage.Status -eq 200 -and $auditPage.Json.data.total -ge 3) "共 $($auditPage.Json.data.total) 条"

    $unread = Invoke-Api -Method GET -Path "/api/notification/unreadCount" -Token $manager
    Check "未读数接口" ($unread.Status -eq 200) "未读 $($unread.Json.data)"

    $notices = Invoke-Api -Method GET -Path "/api/notification/list?unreadOnly=false" -Token $member
    Check "通知列表" ($notices.Status -eq 200 -and @($notices.Json.data).Count -ge 1) "共 $(@($notices.Json.data).Count) 条"

    Write-Host "== 7. Excel 导出 ==" -ForegroundColor Cyan
    $outDir = Join-Path $env:TEMP "plantask-smoke"
    New-Item -ItemType Directory -Path $outDir -Force | Out-Null

    foreach ($kind in @("tasks", "worklogs", "risks")) {
        $exp = Invoke-Api -Method GET -Path "/api/export/$kind`?projectId=$projectId" -Token $manager
        $file = Join-Path $outDir "$kind.xlsx"
        [System.IO.File]::WriteAllBytes($file, $exp.Bytes)
        Check "导出 $kind" ($exp.Status -eq 200 -and $exp.Bytes.Length -gt 2000) "$($exp.Bytes.Length) 字节"
    }

    $expProject = Invoke-Api -Method GET -Path "/api/export/projects" -Token $manager
    $projFile = Join-Path $outDir "projects.xlsx"
    [System.IO.File]::WriteAllBytes($projFile, $expProject.Bytes)
    Check "导出项目汇总" ($expProject.Status -eq 200 -and $expProject.Bytes.Length -gt 2000) "$($expProject.Bytes.Length) 字节"

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Join-Path $outDir "tasks.xlsx"))
    $names = $zip.Entries.FullName
    $zip.Dispose()
    Check "xlsx 结构合法" (($names -contains "xl/worksheets/sheet1.xml") -and ($names -contains "xl/workbook.xml")) "$($names.Count) 个部件"

    $memberExport = Invoke-Api -Method GET -Path "/api/export/tasks?projectId=$projectId" -Token $member
    Check "成员导出应 403" ($memberExport.Status -eq 403) "HTTP $($memberExport.Status)"
}
finally {
    if ($proc -and -not $proc.HasExited) {
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        Write-Host "后端进程已关闭"
    }
    if (Test-Path $tmpFile) { Remove-Item $tmpFile -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host ("冒烟测试完成：通过 {0} 项，失败 {1} 项" -f $passed, $failed) -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
if ($failed -gt 0) { exit 1 }
