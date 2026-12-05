<#
  tuning.ps1 — 七张数值宽表工具。

  唯一可编辑的数值来源是 Content/data/tuning/*.csv（UTF-8 带 BOM 的宽表）：
    characters.csv / units.csv / weapons.csv / items.csv / equipment.csv / global.csv / progression.csv
  每张表首列是 id，一行一个数据项；列顺序与类型见 tools/lib/tuning-common.ps1。
  JSON 仍是运行时数据，CSV 只是编辑入口。

  用法：
    .\tools\tuning.ps1 -Export   从 6 个运行时 JSON + progression 现有数据导出 7 张 CSV
    .\tools\tuning.ps1 -Apply    读 CSV 写回 game/units/weapons/items/equipment.json，然后自动跑 --check
    .\tools\tuning.ps1 -Verify   逐表逐行比较 CSV 与 JSON（默认命令）

  progression.csv 目前只是图鉴占位：-Export 生成、-Verify 只校验格式、-Apply 明确跳过，
  不写 progression.json，也不动现有的升级/解锁数据。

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

# schema、JSON 读写、CSV 读取与宽表校验分别放在 lib/ 下；主脚本只保留命令编排。
. (Join-Path $PSScriptRoot 'lib\tuning-common.ps1')
. (Join-Path $PSScriptRoot 'lib\tuning-json.ps1')
. (Join-Path $PSScriptRoot 'lib\tuning-csv.ps1')

function Set-EntityText($Object, $Row) {
    Set-JsonPropertyIfPresent $Object 'nameKey' $Row.nameKey
    Set-JsonPropertyIfPresent $Object 'descKey' $Row.descKey
    Set-JsonPropertyIfPresent $Object 'icon' $Row.icon
}

function Invoke-Export {
    Load-Content
    if (-not (Test-Path -LiteralPath $script:TuningDir)) {
        New-Item -ItemType Directory -Path $script:TuningDir -Force | Out-Null
    }

    $total = 0
    foreach ($table in $script:Tables) {
        $rows = @(Get-ExportRows $table)
        Write-TuningTable $table $rows
        $total += $rows.Count
        Write-Host "tuning: exported $($table.File) ($($rows.Count) rows x $($table.Columns.Count) columns)"
    }
    Write-Host "tuning: exported $($script:Tables.Count) tables, $total data rows to Content\data\tuning"

    # 写盘后立刻用同一套读取规则回读，保证导出的表能被 Apply / Verify 接受。
    $null = Read-AllTables
    Write-Host 'tuning: export self-check OK'
}

function Invoke-Apply {
    Load-Content
    $tables = Read-AllTables
    $applied = 0

    # characters：唯一一行 default，写回 game.json 的 player* 与 character 元数据。
    $characterRow = @($tables['characters'])[0]
    if ([string]$characterRow.id -ne 'default') {
        Fail "characters.csv 的 id 必须是 'default'（实际 '$($characterRow.id)'）"
    }
    $combat = $script:Game.combat
    Set-JsonPropertyIfPresent $combat 'playerHp' $characterRow.hp
    Set-JsonPropertyIfPresent $combat 'playerAttack' $characterRow.attack
    Set-JsonPropertyIfPresent $combat 'playerDefense' $characterRow.defense
    Set-JsonPropertyIfPresent $combat 'playerMove' $characterRow.move
    Set-JsonPropertyIfPresent $combat 'bodyLength' $characterRow.bodyLength
    Set-JsonPropertyIfPresent $combat 'segmentHp' $characterRow.segmentHp
    Set-JsonPropertyIfPresent $combat 'playerWeapon' $characterRow.startingWeapon
    Set-EntityText $script:Game.character $characterRow
    $applied += @($tables['characters']).Count

    # global：单行 default，写回 game.json 的敌人 / Boss / 回血数值。
    $globalRow = @($tables['global'])[0]
    if ([string]$globalRow.id -ne 'default') {
        Fail "global.csv 的 id 必须是 'default'（实际 '$($globalRow.id)'）"
    }
    Set-JsonPropertyIfPresent $combat 'enemyHp' $globalRow.enemyHp
    Set-JsonPropertyIfPresent $combat 'enemyAttack' $globalRow.enemyAttack
    Set-JsonPropertyIfPresent $combat 'enemyDefense' $globalRow.enemyDefense
    Set-JsonPropertyIfPresent $combat 'enemyMove' $globalRow.enemyMove
    Set-JsonPropertyIfPresent $combat 'enemyGold' $globalRow.enemyGold
    Set-JsonPropertyIfPresent $combat 'enemyChargeTurns' $globalRow.enemyChargeTurns
    Set-JsonPropertyIfPresent $combat 'bossHp' $globalRow.bossHp
    Set-JsonPropertyIfPresent $combat 'bossAttack' $globalRow.bossAttack
    Set-JsonPropertyIfPresent $combat 'regenPerTurn' $globalRow.regenPerTurn
    $applied += @($tables['global']).Count

    foreach ($row in @($tables['units'])) {
        $unit = Find-Entity $script:UnitsRoot.units $row.id
        if ($null -eq $unit) { Fail "内部错误：units.json 找不到 '$($row.id)'" }
        Set-EntityText $unit $row
        Set-JsonPropertyIfPresent $unit 'weapon' $row.weapon
        Set-JsonPropertyIfPresent $unit 'size' $row.size
        Set-JsonPropertyIfPresent $unit 'moveSpeed' $row.moveSpeed
        Set-JsonPropertyIfPresent $unit 'recovery' $row.recovery
        Set-JsonPropertyIfPresent $unit 'behavior' $row.behavior
        # hp / attack 为空 = 不写覆盖字段，让该单位继承 global 的小怪数值。
        if ($null -eq $row.hp) { Remove-JsonProperty $unit 'hp' } else { Set-JsonProperty $unit 'hp' $row.hp }
        if ($null -eq $row.attack) { Remove-JsonProperty $unit 'attack' } else { Set-JsonProperty $unit 'attack' $row.attack }
        $applied++
    }

    foreach ($row in @($tables['weapons'])) {
        $weapon = Find-Entity $script:WeaponsRoot.weapons $row.id
        if ($null -eq $weapon) { Fail "内部错误：weapons.json 找不到 '$($row.id)'" }
        Set-EntityText $weapon $row
        Set-JsonPropertyIfPresent $weapon 'kind' $row.kind
        Set-JsonPropertyIfPresent $weapon 'damage' $row.damage
        Set-JsonPropertyIfPresent $weapon 'cooldown' $row.cooldown
        Set-JsonPropertyIfPresent $weapon 'range' $row.range
        Set-JsonPropertyIfPresent $weapon 'firePattern' $row.firePattern
        Set-JsonPropertyIfPresent $weapon 'bulletCount' $row.bulletCount
        Set-JsonPropertyIfPresent $weapon 'bulletType' $row.bulletType
        Set-JsonPropertyIfPresent $weapon 'pierce' $row.pierce
        Set-JsonPropertyIfPresent $weapon 'playerCellsPerTurn' $row.playerCellsPerTurn
        $applied++
    }

    foreach ($row in @($tables['items'])) {
        $item = Find-Entity $script:ItemsRoot.items $row.id
        if ($null -eq $item) { Fail "内部错误：items.json 找不到 '$($row.id)'" }
        Set-EntityText $item $row
        Set-JsonPropertyIfPresent $item 'kind' $row.kind
        Set-JsonPropertyIfPresent $item 'amount' $row.amount
        Set-JsonPropertyIfPresent $item 'durationTurns' $row.durationTurns
        $applied++
    }

    foreach ($row in @($tables['equipment'])) {
        $equipment = Find-Entity $script:EquipmentRoot.equipment $row.id
        if ($null -eq $equipment) { Fail "内部错误：equipment.json 找不到 '$($row.id)'" }
        Set-EntityText $equipment $row
        Set-JsonPropertyIfPresent $equipment 'attack' $row.attack
        Set-JsonPropertyIfPresent $equipment 'defense' $row.defense
        $applied++
    }

    # progression.csv 尚未接运行时：明确跳过，不碰 progression.json。
    Write-Host 'progression: skipped (catalog not wired yet)'

    Write-JsonFile 'game.json' $script:Game
    Write-JsonFile 'units.json' $script:UnitsRoot
    Write-JsonFile 'weapons.json' $script:WeaponsRoot
    Write-JsonFile 'items.json' $script:ItemsRoot
    Write-JsonFile 'equipment.json' $script:EquipmentRoot

    Write-Host "tuning: applied $applied rows; running --check..."
    & (Join-Path $PSScriptRoot 'run-game.ps1') --check
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'tuning: APPLY FAILED（--check 未通过；JSON 已按 CSV 写入，修正 CSV 后重新 -Apply）'
        exit 1
    }
    Write-Host "tuning: APPLY OK ($applied rows)"
}

# 逐列比较 CSV 与 JSON。空单元格按列语义处理：
#   inherit  = units 的 hp/attack：空表示 JSON 里不该有覆盖字段
#   always   = 其余列：空表示不比较
function Add-Mismatch($Mismatches, [string]$File, [string]$Id, [string]$Column,
    $CsvValue, $JsonObject, [string]$JsonName, [string]$Mode = 'always') {
    $property = $null
    if ($null -ne $JsonObject) { $property = $JsonObject.PSObject.Properties[$JsonName] }

    if ($null -eq $CsvValue) {
        if ($Mode -eq 'inherit' -and $null -ne $property) {
            [void]$Mismatches.Add("MISMATCH $File/$Id/$($Column): csv=<empty> json=$(Format-DisplayValue $property.Value)")
        }
        return
    }
    if ($null -eq $property) {
        [void]$Mismatches.Add("MISMATCH $File/$Id/$($Column): csv=$(Format-DisplayValue $CsvValue) json=<missing>")
        return
    }
    if (-not (Test-SameValue $CsvValue $property.Value)) {
        [void]$Mismatches.Add("MISMATCH $File/$Id/$($Column): csv=$(Format-DisplayValue $CsvValue) json=$(Format-DisplayValue $property.Value)")
    }
}

function Invoke-Verify {
    Load-Content
    $tables = Read-AllTables
    $mismatches = New-Object System.Collections.ArrayList

    $characterRow = @($tables['characters'])[0]
    $character = Get-CharacterBlock
    $combat = $script:Game.combat
    $file = 'characters.csv'
    $id = [string]$characterRow.id
    Add-Mismatch $mismatches $file $id 'nameKey' $characterRow.nameKey $character 'nameKey'
    Add-Mismatch $mismatches $file $id 'descKey' $characterRow.descKey $character 'descKey'
    Add-Mismatch $mismatches $file $id 'icon' $characterRow.icon $character 'icon'
    Add-Mismatch $mismatches $file $id 'hp' $characterRow.hp $combat 'playerHp'
    Add-Mismatch $mismatches $file $id 'attack' $characterRow.attack $combat 'playerAttack'
    Add-Mismatch $mismatches $file $id 'defense' $characterRow.defense $combat 'playerDefense'
    Add-Mismatch $mismatches $file $id 'move' $characterRow.move $combat 'playerMove'
    Add-Mismatch $mismatches $file $id 'bodyLength' $characterRow.bodyLength $combat 'bodyLength'
    Add-Mismatch $mismatches $file $id 'segmentHp' $characterRow.segmentHp $combat 'segmentHp'
    Add-Mismatch $mismatches $file $id 'startingWeapon' $characterRow.startingWeapon $combat 'playerWeapon'

    $globalRow = @($tables['global'])[0]
    $file = 'global.csv'
    $id = [string]$globalRow.id
    Add-Mismatch $mismatches $file $id 'enemyHp' $globalRow.enemyHp $combat 'enemyHp'
    Add-Mismatch $mismatches $file $id 'enemyAttack' $globalRow.enemyAttack $combat 'enemyAttack'
    Add-Mismatch $mismatches $file $id 'enemyDefense' $globalRow.enemyDefense $combat 'enemyDefense'
    Add-Mismatch $mismatches $file $id 'enemyMove' $globalRow.enemyMove $combat 'enemyMove'
    Add-Mismatch $mismatches $file $id 'enemyGold' $globalRow.enemyGold $combat 'enemyGold'
    Add-Mismatch $mismatches $file $id 'enemyChargeTurns' $globalRow.enemyChargeTurns $combat 'enemyChargeTurns'
    Add-Mismatch $mismatches $file $id 'bossHp' $globalRow.bossHp $combat 'bossHp'
    Add-Mismatch $mismatches $file $id 'bossAttack' $globalRow.bossAttack $combat 'bossAttack'
    Add-Mismatch $mismatches $file $id 'regenPerTurn' $globalRow.regenPerTurn $combat 'regenPerTurn'

    foreach ($row in @($tables['units'])) {
        $unit = Find-Entity $script:UnitsRoot.units $row.id
        $file = 'units.csv'
        $id = [string]$row.id
        Add-Mismatch $mismatches $file $id 'nameKey' $row.nameKey $unit 'nameKey'
        Add-Mismatch $mismatches $file $id 'descKey' $row.descKey $unit 'descKey'
        Add-Mismatch $mismatches $file $id 'icon' $row.icon $unit 'icon'
        Add-Mismatch $mismatches $file $id 'hp' $row.hp $unit 'hp' 'inherit'
        Add-Mismatch $mismatches $file $id 'attack' $row.attack $unit 'attack' 'inherit'
        Add-Mismatch $mismatches $file $id 'weapon' $row.weapon $unit 'weapon'
        Add-Mismatch $mismatches $file $id 'size' $row.size $unit 'size'
        Add-Mismatch $mismatches $file $id 'moveSpeed' $row.moveSpeed $unit 'moveSpeed'
        Add-Mismatch $mismatches $file $id 'recovery' $row.recovery $unit 'recovery'
        Add-Mismatch $mismatches $file $id 'behavior' $row.behavior $unit 'behavior'
    }

    foreach ($row in @($tables['weapons'])) {
        $weapon = Find-Entity $script:WeaponsRoot.weapons $row.id
        $file = 'weapons.csv'
        $id = [string]$row.id
        Add-Mismatch $mismatches $file $id 'nameKey' $row.nameKey $weapon 'nameKey'
        Add-Mismatch $mismatches $file $id 'descKey' $row.descKey $weapon 'descKey'
        Add-Mismatch $mismatches $file $id 'icon' $row.icon $weapon 'icon'
        Add-Mismatch $mismatches $file $id 'kind' $row.kind $weapon 'kind'
        Add-Mismatch $mismatches $file $id 'damage' $row.damage $weapon 'damage'
        Add-Mismatch $mismatches $file $id 'cooldown' $row.cooldown $weapon 'cooldown'
        Add-Mismatch $mismatches $file $id 'range' $row.range $weapon 'range'
        Add-Mismatch $mismatches $file $id 'firePattern' $row.firePattern $weapon 'firePattern'
        Add-Mismatch $mismatches $file $id 'bulletCount' $row.bulletCount $weapon 'bulletCount'
        Add-Mismatch $mismatches $file $id 'bulletType' $row.bulletType $weapon 'bulletType'
        Add-Mismatch $mismatches $file $id 'pierce' $row.pierce $weapon 'pierce'
        Add-Mismatch $mismatches $file $id 'playerCellsPerTurn' $row.playerCellsPerTurn $weapon 'playerCellsPerTurn'
    }

    foreach ($row in @($tables['items'])) {
        $item = Find-Entity $script:ItemsRoot.items $row.id
        $file = 'items.csv'
        $id = [string]$row.id
        Add-Mismatch $mismatches $file $id 'nameKey' $row.nameKey $item 'nameKey'
        Add-Mismatch $mismatches $file $id 'descKey' $row.descKey $item 'descKey'
        Add-Mismatch $mismatches $file $id 'icon' $row.icon $item 'icon'
        Add-Mismatch $mismatches $file $id 'kind' $row.kind $item 'kind'
        Add-Mismatch $mismatches $file $id 'amount' $row.amount $item 'amount'
        Add-Mismatch $mismatches $file $id 'durationTurns' $row.durationTurns $item 'durationTurns'
    }

    foreach ($row in @($tables['equipment'])) {
        $equipment = Find-Entity $script:EquipmentRoot.equipment $row.id
        $file = 'equipment.csv'
        $id = [string]$row.id
        Add-Mismatch $mismatches $file $id 'nameKey' $row.nameKey $equipment 'nameKey'
        Add-Mismatch $mismatches $file $id 'descKey' $row.descKey $equipment 'descKey'
        Add-Mismatch $mismatches $file $id 'icon' $row.icon $equipment 'icon'
        Add-Mismatch $mismatches $file $id 'attack' $row.attack $equipment 'attack'
        Add-Mismatch $mismatches $file $id 'defense' $row.defense $equipment 'defense'
    }

    # progression 只校验格式（读取时已完成），不参与 JSON 对比。
    Write-Host 'progression: format OK (catalog not wired yet)'

    if ($mismatches.Count -gt 0) {
        foreach ($mismatch in $mismatches) { Write-Host $mismatch }
        Write-Host "TUNING FAILED ($($mismatches.Count) mismatches)"
        exit 1
    }

    $totalRows = 0
    foreach ($name in $tables.Keys) { $totalRows += @($tables[$name]).Count }
    Write-Host "TUNING OK ($($script:Tables.Count) tables, $totalRows rows)"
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
