<#
  run-game.ps1 - one entry point for every automated check.

  --check                 validate content data, i18n columns and key references
  --simulate [--runs N]    headless Model runs + numeric report
  --play [--turns N]       one scripted Model run with a turn log
  --shot <screen> <png>    offscreen render of a screen (Unity batchmode)
  --no-build               skip rebuilding the CLI (not recommended)

  Exit codes: 0 ok, 1 check/run failed, 2 usage error.
#>

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cliDll = Join-Path $root 'tools\ModelHarness\bin\Debug\net8.0\Rougelike.ModelHarness.dll'
$cliProj = Join-Path $root 'tools\ModelHarness\ModelHarness.csproj'

$check = $false
$selftest = $false
$simulate = $false
$play = $false
$shotScreen = $null
$shotPath = $null
$runs = 200
$seed = 12345
$turns = 60
$json = $false
$noBuild = $false
$width = 960
$height = 720

for ($i = 0; $i -lt $args.Count; $i++) {
    switch ([string]$args[$i]) {
        '--check'    { $check = $true }
        '--simulate' { $simulate = $true }
        '--play'     { $play = $true }
        '--selftest' { $selftest = $true }
        '--json'     { $json = $true }
        '--no-build' { $noBuild = $true }
        '--runs'     { $i++; $runs = [int]$args[$i] }
        '--seed'     { $i++; $seed = [int]$args[$i] }
        '--turns'    { $i++; $turns = [int]$args[$i] }
        '--width'    { $i++; $width = [int]$args[$i] }
        '--height'   { $i++; $height = [int]$args[$i] }
        '--shot'     { $i++; $shotScreen = [string]$args[$i]; if ($i + 1 -lt $args.Count) { $i++; $shotPath = [string]$args[$i] } }
        '-h' { Write-Host 'usage: run-game.ps1 [--check] [--selftest] [--simulate --runs N] [--play --turns N] [--shot board|hover out\board.png]'; exit 0 }
        default { Write-Error "unknown argument '$($args[$i])'"; exit 2 }
    }
}

# 数值总表漂移检查放在最前：CSV 与 JSON 不一致时直接退出，不编译、不跑 dotnet。
# tuning.csv 不存在时跳过，保持旧流程可用。
if ($check) {
    $tuningCsv = Join-Path $root 'Content\data\tuning.csv'
    if (Test-Path -LiteralPath $tuningCsv) {
        & (Join-Path $PSScriptRoot 'tuning.ps1') -Verify
        if ($LASTEXITCODE -ne 0) {
            Write-Host 'FAIL: tuning.csv 与 JSON 不一致；先改 CSV 再运行 .\tools\tuning.ps1 -Apply'
            exit 1
        }
    }
}

if (-not ($check -or $selftest -or $simulate -or $play -or $shotScreen)) {
    Write-Host 'nothing to do: pass --check, --selftest, --simulate, --play or --shot (see --help)'
    exit 2
}

# Always build: a stale CLI would report numbers for code that no longer exists.
if (-not $noBuild) {
    & dotnet build $cliProj -v q --nologo | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FAIL: model CLI did not build"
        exit 1
    }
}

$exit = 0

if ($check) {
    $cliArgs = @('--check', '--content', (Join-Path $root 'Content'), '--source', $root)
    if ($json) { $cliArgs += '--json' }
    & dotnet $cliDll @cliArgs
    if ($LASTEXITCODE -ne 0) { $exit = 1 }
}

if ($simulate) {
    $cliArgs = @('--simulate', '--content', (Join-Path $root 'Content'), '--runs', $runs, '--seed', $seed)
    if ($json) { $cliArgs += '--json' }
    & dotnet $cliDll @cliArgs
    if ($LASTEXITCODE -ne 0) { $exit = 1 }
}

if ($selftest) {
    & dotnet $cliDll --selftest --content (Join-Path $root 'Content') --source $root
    if ($LASTEXITCODE -ne 0) { $exit = 1 }
}

if ($play) {
    $cliArgs = @('--play', '--content', (Join-Path $root 'Content'), '--turns', $turns, '--seed', $seed)
    & dotnet $cliDll @cliArgs
    if ($LASTEXITCODE -ne 0) { $exit = 1 }
}

if ($shotScreen) {
    if ($shotScreen -notin @('board','shop','meta','portal','iris','start','boss','hover')) {
        Write-Error "unknown screen '$shotScreen' (available: board, shop, meta, portal, iris, start, boss, hover)"
        exit 2
    }
    if (-not $shotPath) { $shotPath = Join-Path $root 'out\board.png' }
    if (-not [System.IO.Path]::IsPathRooted($shotPath)) { $shotPath = Join-Path $root $shotPath }

    $version = (Select-String -Path (Join-Path $root 'ProjectSettings\ProjectVersion.txt') -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value
    $candidates = @(
        $env:UNITY_EDITOR,
        "E:\Unity\$version\Editor\Unity.exe",
        "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
    ) | Where-Object { $_ -and (Test-Path $_) }
    if (-not $candidates) {
        Write-Error "cannot find Unity $version; set `$env:UNITY_EDITOR to Unity.exe"
        exit 2
    }
    $unity = @($candidates) | Select-Object -First 1
    $log = Join-Path $root 'Logs\run-game-shot.log'
    $unityArgs = @(
        '-batchmode', '-projectPath', $root,
        '-executeMethod', 'Rougelike.EditorTools.ShotTool.CaptureBoard',
        '-shotPath', $shotPath, '-shotWidth', $width, '-shotHeight', $height, '-shotSeed', $seed, '-shotScreen', $shotScreen,
        '-logFile', $log
    )
    Remove-Item $shotPath -ErrorAction SilentlyContinue
    $proc = Start-Process -FilePath $unity -ArgumentList $unityArgs -Wait -PassThru
    $result = Select-String -Path $log -Pattern 'SHOT OK|SHOT FAIL' | Select-Object -Last 1
    if ($proc.ExitCode -ne 0 -or -not (Test-Path $shotPath) -or -not $result -or $result.Line -like '*FAIL*') {
        Write-Host ($(if ($result) { $result.Line } else { "SHOT FAIL: no result in $log" }))
        Write-Host 'FAIL'
        exit 1
    }
    Write-Host $result.Line
}

exit $exit
