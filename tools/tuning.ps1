<#
  tuning.ps1 — 统一数值表工具。

  唯一可编辑的数值来源是 Content/data/tuning.csv（UTF-8 带 BOM 的长表）：
    category,id,field,value,note

  用法：
    .\tools\tuning.ps1 -Export   从现有 JSON 生成/覆盖 CSV（保留已存在的中文 note）
    .\tools\tuning.ps1 -Apply    读 CSV 写回 JSON，然后自动跑 run-game.ps1 --check
    .\tools\tuning.ps1 -Verify   逐字段比较 CSV 与 JSON（默认命令）

  退出码：0 通过，1 校验/同步失败，2 用法错误。
#>
[CmdletBinding()]
param(
    [switch]$Export,
    [switch]$Apply,
    [switch]$Verify
)

$ErrorActionPreference = 'Stop'
$script:Root = Split-Path -Parent $PSScriptRoot
$script:DataDir = Join-Path $script:Root 'Content\data'
$script:CsvPath = Join-Path $script:DataDir 'tuning.csv'
$script:Invariant = [System.Globalization.CultureInfo]::InvariantCulture

# schema、JSON 读写、CSV 校验分别放在 lib/ 下；主脚本只保留命令编排。
. (Join-Path $PSScriptRoot 'lib\tuning-common.ps1')
. (Join-Path $PSScriptRoot 'lib\tuning-json.ps1')
. (Join-Path $PSScriptRoot 'lib\tuning-csv.ps1')

function Invoke-Export {
    Load-Content
    $notes = Get-ExistingNotes
    $rows = @(Get-ExpectedRows)

    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('category,id,field,value,note')
    foreach ($row in $rows) {
        $key = Get-RowKey $row.Category $row.Id $row.Field
        $note = if ($notes.ContainsKey($key)) { $notes[$key] } else { Get-DefaultNote $row.Category $row.Field }
        $valueText = if ($row.Value -is [string]) { [string]$row.Value } else { Get-NumberText $row.Value }
        $fields = @(
            (ConvertTo-CsvField $row.Category),
            (ConvertTo-CsvField $row.Id),
            (ConvertTo-CsvField $row.Field),
            (ConvertTo-CsvField $valueText),
            (ConvertTo-CsvField $note)
        )
        $lines.Add(($fields -join ','))
    }

    $text = ($lines -join "`r`n") + "`r`n"
    [System.IO.File]::WriteAllText($script:CsvPath, $text, (New-Object System.Text.UTF8Encoding($true)))
    Write-Host "tuning: exported $($rows.Count) rows to Content\data\tuning.csv"
}

function Invoke-Apply {
    Load-Content
    $rows = @(Read-TuningCsv)
    $expected = @(Get-ExpectedRows)

    $actualMap = @{}
    foreach ($row in $rows) { $actualMap[(Get-RowKey $row.Category $row.Id $row.Field)] = $row }

    # CSV 必须覆盖 JSON 里已有的可调字段；价格行由上面的连续性检查负责。
    $missing = @()
    foreach ($row in $expected) {
        if ($row.Category -eq 'progression' -and $row.Field -match '^price[1-9]\d*$') { continue }
        if (-not $actualMap.ContainsKey((Get-RowKey $row.Category $row.Id $row.Field))) {
            $missing += (Show-Key $row)
        }
    }
    if ($missing.Count -gt 0) {
        Fail ("CSV 缺少 JSON 中已有的可调字段：" + ($missing -join ', '))
    }

    $grouped = @{}
    foreach ($row in $rows) {
        $groupKey = "$($row.Category)|$($row.Id)"
        if (-not $grouped.ContainsKey($groupKey)) {
            $grouped[$groupKey] = New-Object System.Collections.ArrayList
        }
        [void]$grouped[$groupKey].Add($row)
    }

    $combatRows = @()
    if ($grouped.ContainsKey('combat|')) { $combatRows = @($grouped['combat|']) }
    foreach ($field in $script:CombatFields) {
        $row = $combatRows | Where-Object { $_.Field -eq $field } | Select-Object -First 1
        if (-not $row) { Fail "combat 缺少字段 $field" }
        Set-JsonProperty $script:Game.combat $field $row.Value
    }

    foreach ($category in @('unit', 'weapon', 'item', 'equipment')) {
        foreach ($entity in @(Get-Entities $category)) {
            $groupKey = "$category|$([string]$entity.id)"
            if (-not $grouped.ContainsKey($groupKey)) { continue }
            foreach ($row in @($grouped[$groupKey])) {
                Set-JsonProperty $entity $row.Field $row.Value
            }
        }
    }

    foreach ($upgrade in @(Get-Entities 'progression')) {
        $id = [string]$upgrade.id
        $groupKey = "progression|$id"
        if (-not $grouped.ContainsKey($groupKey)) { continue }
        $upgradeRows = @($grouped[$groupKey])
        foreach ($row in $upgradeRows) {
            if ($row.Field -match '^price[1-9]\d*$') { continue }
            Set-JsonProperty $upgrade $row.Field $row.Value
        }
        $priceRows = @($upgradeRows | Where-Object { $_.Field -match '^price[1-9]\d*$' } |
            Sort-Object { [int]($_.Field -replace '^price', '') })
        $prices = @()
        foreach ($row in $priceRows) { $prices += [int]$row.Value }
        Set-JsonProperty $upgrade 'prices' $prices
    }

    foreach ($property in @($script:ProgressionRoot.unlockPrices.PSObject.Properties)) {
        $groupKey = "unlock|$($property.Name)"
        if (-not $grouped.ContainsKey($groupKey)) { continue }
        $row = @($grouped[$groupKey]) | Select-Object -First 1
        Set-JsonProperty $script:ProgressionRoot.unlockPrices ([string]$property.Name) $row.Value
    }

    Write-JsonFile 'game.json' $script:Game
    Write-JsonFile 'units.json' $script:UnitsRoot
    Write-JsonFile 'weapons.json' $script:WeaponsRoot
    Write-JsonFile 'items.json' $script:ItemsRoot
    Write-JsonFile 'equipment.json' $script:EquipmentRoot
    Write-JsonFile 'progression.json' $script:ProgressionRoot
    Write-Host "tuning: applied $($rows.Count) rows; running --check..."

    & (Join-Path $PSScriptRoot 'run-game.ps1') --check
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'tuning: APPLY FAILED（--check 未通过；JSON 已按 CSV 写入，修正 CSV 后重新 -Apply）'
        exit 1
    }
    Write-Host "tuning: APPLY OK ($($rows.Count) rows)"
}

function Invoke-Verify {
    Load-Content
    $rows = @(Read-TuningCsv)
    $expected = @(Get-ExpectedRows)

    $actualMap = @{}
    foreach ($row in $rows) { $actualMap[(Get-RowKey $row.Category $row.Id $row.Field)] = $row }

    $mismatches = New-Object System.Collections.ArrayList
    $expectedKeys = @{}
    foreach ($row in $expected) {
        $key = Get-RowKey $row.Category $row.Id $row.Field
        $expectedKeys[$key] = $true
        if (-not $actualMap.ContainsKey($key)) {
            [void]$mismatches.Add("MISMATCH $(Show-Key $row): csv=<missing> json=$(Format-DisplayValue $row.Value)")
        } elseif (-not (Test-SameValue $actualMap[$key].Value $row.Value)) {
            [void]$mismatches.Add("MISMATCH $(Show-Key $row): csv=$($actualMap[$key].RawValue) json=$(Format-DisplayValue $row.Value)")
        }
    }
    foreach ($row in $rows) {
        if (-not $expectedKeys.ContainsKey((Get-RowKey $row.Category $row.Id $row.Field))) {
            [void]$mismatches.Add("MISMATCH $(Show-Key $row): csv=$($row.RawValue) json=<missing>")
        }
    }

    if ($mismatches.Count -gt 0) {
        foreach ($mismatch in $mismatches) { Write-Host $mismatch }
        Write-Host "TUNING FAILED ($($mismatches.Count) mismatches)"
        exit 1
    }
    Write-Host "TUNING OK ($($rows.Count) rows)"
}

$commandCount = 0
if ($Export) { $commandCount++ }
if ($Apply) { $commandCount++ }
if ($Verify) { $commandCount++ }
if ($commandCount -gt 1) {
    Write-Host 'usage: tuning.ps1 [-Export | -Apply | -Verify]'
    exit 2
}
if ($commandCount -eq 0) { $Verify = $true }

if ($Export) {
    Invoke-Export
    exit 0
}
if ($Apply) {
    Invoke-Apply
    exit 0
}
Invoke-Verify
exit 0
