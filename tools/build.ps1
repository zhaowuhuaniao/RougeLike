<#
  build.ps1 — Windows x64 一键打包。

  流程：
    1. 跑 tools/pack.ps1（内容检查 + 把 Content 镜像到 StreamingAssets）；-NoPack 可跳过；
    2. 调 Unity batchmode 执行 Rougelike.EditorTools.BuildPlayer.BuildWindows；
    3. 校验 exe 存在且大小大于 0，失败退出非 0，并打印 out\build\build.log 末尾。

  用法：
    .\tools\build.ps1
    .\tools\build.ps1 -NoPack
    .\tools\build.ps1 -Output out\my-build\Rougelike.exe
    .\tools\build.ps1 -Output out\my-build        # 目录，产物为该目录下的 Rougelike.exe
    .\tools\build.ps1 -TimeoutMinutes 20

  环境变量：
    UNITY_PATH 覆盖 Unity.exe 路径；未设置时按 E:\Unity\<工程版本>\Editor\Unity.exe 约定查找。

  约定：脚本本身不启动游戏，也不杀任何进程；工程被编辑器占用时只报错退出。
#>
[CmdletBinding()]
param(
    [switch]$NoPack,
    [string]$Output = 'out\build\Rougelike.exe',
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$logDir = Join-Path $root 'out\build'
$logPath = Join-Path $logDir 'build.log'

function Write-Step([string]$message) {
    Write-Host "build: $message"
}

function Fail([string]$message) {
    Write-Host "build: FAILED - $message"
    exit 1
}

function Show-LogTail([int]$lines = 40) {
    if (Test-Path -LiteralPath $logPath) {
        Write-Host "build: ---- build.log 末尾 $lines 行 ----"
        Get-Content -LiteralPath $logPath -Tail $lines | ForEach-Object { Write-Host $_ }
        Write-Host 'build: ---- build.log 结束 ----'
    }
    else {
        Write-Host "build: 没有生成日志 $logPath"
    }
}

# ---------- 1. 解析 Unity 路径 ----------
$version = $null
$versionFile = Join-Path $root 'ProjectSettings\ProjectVersion.txt'
if (Test-Path -LiteralPath $versionFile) {
    $versionMatch = Select-String -LiteralPath $versionFile -Pattern 'm_EditorVersion:\s*(.+)' | Select-Object -First 1
    if ($versionMatch) { $version = $versionMatch.Matches[0].Groups[1].Value.Trim() }
}

$candidates = @(
    $env:UNITY_PATH,
    $(if ($version) { "E:\Unity\$version\Editor\Unity.exe" }),
    $env:UNITY_EDITOR,
    $(if ($version) { "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" })
) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) }
$unity = @($candidates) | Select-Object -First 1
if (-not $unity) {
    Fail "找不到 Unity.exe（工程版本 $version）。请设置环境变量 UNITY_PATH 指向 Unity.exe。"
}

# ---------- 2. 检查工程是否被编辑器占用 ----------
$lockFile = Join-Path $root 'Temp\UnityLockfile'
$busy = $null
$unityProcesses = @()
try { $unityProcesses = @(Get-Process -Name Unity -ErrorAction Stop) } catch { $unityProcesses = @() }

if ($unityProcesses.Count -gt 0) {
    $matchedPid = $null
    try {
        $cimProcesses = @(Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" -ErrorAction Stop)
        foreach ($p in $cimProcesses) {
            if ($p.CommandLine -and $p.CommandLine.IndexOf($root, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
                $matchedPid = $p.ProcessId
                break
            }
        }
        if ($matchedPid) {
            $busy = "Unity.exe（pid $matchedPid）已经打开本工程"
        }
        elseif (Test-Path -LiteralPath $lockFile) {
            $busy = '检测到 Unity 进程和 Temp\UnityLockfile，无法确认它不是本工程'
        }
    }
    catch {
        if (Test-Path -LiteralPath $lockFile) {
            $busy = '检测到 Unity 进程和 Temp\UnityLockfile，无法确认它不是本工程'
        }
    }
}

if (-not $busy -and (Test-Path -LiteralPath $lockFile)) {
    # 没有进程持有锁文件时能独占打开；打不开说明仍被编辑器占用。
    try {
        $stream = [System.IO.File]::Open($lockFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $stream.Close()
    }
    catch {
        $busy = 'Temp\UnityLockfile 正被占用'
    }
    if (-not $busy) {
        Remove-Item -LiteralPath $lockFile -Force
        Write-Step '清理上次异常退出留下的 Temp\UnityLockfile'
    }
}

if ($busy) {
    Fail "工程被占用：$busy。请先关闭编辑器再打包（本脚本不会杀进程）。"
}

Write-Step "Unity: $unity"

# ---------- 3. 内容检查 + 镜像 Content ----------
if ($NoPack) {
    Write-Step '按 -NoPack 跳过 pack.ps1（使用现有 StreamingAssets\Content）'
}
else {
    Write-Step '第一步：内容检查 + 镜像 Content 到 StreamingAssets（tools\pack.ps1）'
    & (Join-Path $PSScriptRoot 'pack.ps1')
    if ($LASTEXITCODE -ne 0) {
        Fail 'pack.ps1 失败，构建中止（先修内容检查，再重新打包）'
    }
}

# ---------- 4. 解析产物路径 ----------
if ([string]::IsNullOrWhiteSpace($Output)) { $Output = 'out\build\Rougelike.exe' }
if (-not [System.IO.Path]::IsPathRooted($Output)) { $Output = Join-Path $root $Output }
if ([System.IO.Path]::GetExtension($Output) -ine '.exe') {
    $Output = Join-Path $Output 'Rougelike.exe'
}
$outputPath = [System.IO.Path]::GetFullPath($Output)
# Unity 的数据目录是「exe 去掉扩展名 + _Data」，不能直接 ChangeExtension（会得到 Rougelike._Data）。
$dataDir = Join-Path (Split-Path -Parent $outputPath) ([System.IO.Path]::GetFileNameWithoutExtension($outputPath) + '_Data')

New-Item -ItemType Directory -Path (Split-Path -Parent $outputPath) -Force | Out-Null
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
Remove-Item -LiteralPath $logPath -Force -ErrorAction SilentlyContinue
# 删掉旧 exe，避免本次构建失败却校验到上一次的产物。
if (Test-Path -LiteralPath $outputPath) { Remove-Item -LiteralPath $outputPath -Force }

# ---------- 5. Unity batchmode 构建 ----------
Write-Step '第二步：Unity batchmode 构建 Windows x64'
Write-Step "产物：$outputPath"
Write-Step "日志：$logPath"

$unityArgs = '-batchmode -projectPath "{0}" -executeMethod Rougelike.EditorTools.BuildPlayer.BuildWindows -buildOutput "{1}" -logFile "{2}"' -f $root, $outputPath, $logPath
$started = Get-Date
$proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru
$timeoutMs = [int]([math]::Max(1, $TimeoutMinutes) * 60 * 1000)
try {
    $finished = $proc.WaitForExit($timeoutMs)
}
catch {
    Fail "等待 Unity 结束失败：$($_.Exception.Message)"
}

$elapsed = (Get-Date) - $started
if (-not $finished) {
    Write-Host ("build: Unity 超过 {0} 分钟仍未结束（pid {1}），按约定不杀进程，请手动处理。" -f $TimeoutMinutes, $proc.Id)
    Show-LogTail
    exit 1
}
$exitCode = $proc.ExitCode

# ---------- 6. 校验产物与日志 ----------
Write-Step '第三步：校验 exe 与构建日志'
$ok = $true
$size = 0

if ($exitCode -ne 0) {
    Write-Host "build: Unity 退出码 $exitCode"
    $ok = $false
}

if (Test-Path -LiteralPath $outputPath -PathType Leaf) {
    $size = (Get-Item -LiteralPath $outputPath).Length
    if ($size -le 0) {
        Write-Host "build: 产物大小为 0：$outputPath"
        $ok = $false
    }
}
else {
    Write-Host "build: 产物不存在：$outputPath"
    $ok = $false
}

if (Test-Path -LiteralPath $dataDir -PathType Container) {
    $contentDir = Join-Path $dataDir 'StreamingAssets\Content'
    if (Test-Path -LiteralPath $contentDir) {
        Write-Step 'StreamingAssets\Content 已打进包'
    }
    else {
        Write-Host 'build: 警告 - 包里没有 StreamingAssets\Content（-NoPack 且尚未镜像过？）'
    }
}
else {
    Write-Host "build: 产物数据目录不存在：$dataDir"
    $ok = $false
}

$hasOk = $false
$hasFail = $false
$compileErrors = 0
if (Test-Path -LiteralPath $logPath) {
    $hasOk = [bool](Select-String -LiteralPath $logPath -Pattern 'BUILD OK' -SimpleMatch -Quiet)
    $hasFail = [bool](Select-String -LiteralPath $logPath -Pattern 'BUILD FAIL' -SimpleMatch -Quiet)
    $compileErrors = @(Select-String -LiteralPath $logPath -Pattern 'error CS\d+').Count
}
if (-not $hasOk) {
    Write-Host 'build: 日志里没有 BUILD OK 标记'
    $ok = $false
}
if ($hasFail) {
    Write-Host 'build: 日志里有 BUILD FAIL 标记'
    $ok = $false
}
if ($compileErrors -gt 0) {
    Write-Host "build: 日志里有 $compileErrors 行 error CS 编译错误"
    $ok = $false
}

if (-not $ok) {
    Show-LogTail
    Write-Host 'build: 构建失败'
    exit 1
}

Write-Step '构建成功'
Write-Host ("build: exe  = {0}" -f $outputPath)
Write-Host ("build: 大小 = {0:N1} MB（{1} 字节）" -f ($size / 1MB), $size)
Write-Host ("build: 耗时 = {0:mm\:ss}" -f $elapsed)
Write-Host ("build: 日志 = {0}" -f $logPath)
exit 0
