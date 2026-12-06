<#
  tuning-csv.ps1 — 七张宽表 CSV 的导出、读取与格式校验。
  由 tools/tuning.ps1 点源加载。

  CSV 约定：UTF-8 带 BOM、CRLF、首列 id、一行一个实体、列顺序固定（见 tuning-common.ps1）。
  空单元格的语义：
    icon / descKey        空 = 保持 JSON 原值（Verify 不比较）
    units 的 hp / attack  空 = 不写覆盖字段（继承 global）
    其余数值              空 = 不修改，绝不写 0
#>

function ConvertTo-CsvField([string]$Text) {
    if ($null -eq $Text) { return '' }
    if ($Text -match '[",\r\n]') {
        return '"' + ($Text -replace '"', '""') + '"'
    }
    return $Text
}

function Get-CellText($Value) {
    if ($null -eq $Value) { return '' }
    if ($Value -is [string]) { return $Value }
    if ($Value -is [bool]) { return $(if ($Value) { 'true' } else { 'false' }) }
    return Get-NumberText $Value
}

function Get-JsonOptionalString($Object, [string]$Name) {
    $property = $Object.PSObject.Properties[$Name]
    if (-not $property -or $null -eq $property.Value) { return '' }
    return [string]$property.Value
}

function Get-JsonRequiredValue($Object, [string]$Name, [string]$Where) {
    $property = $Object.PSObject.Properties[$Name]
    if (-not $property -or $null -eq $property.Value) { Fail "$Where 缺少字段 '$Name'" }
    return $property.Value
}

function Get-JsonOptionalValue($Object, [string]$Name) {
    $property = $Object.PSObject.Properties[$Name]
    if (-not $property) { return $null }
    return $property.Value
}

# 从 6 个运行时 JSON 构造一张表的导出数据；progression 从 unlockPrices + weapons.json 推导。
function Get-ExportRows($Table) {
    switch ($Table.Name) {
        'characters' {
            $character = Get-CharacterBlock
            $combat = $script:Game.combat
            $where = 'game.json character'
            return @([ordered]@{
                id             = [string]$character.id
                nameKey        = [string](Get-JsonRequiredValue $character 'nameKey' $where)
                descKey        = Get-JsonOptionalString $character 'descKey'
                icon           = Get-JsonOptionalString $character 'icon'
                hp             = Get-JsonRequiredValue $combat 'playerHp' 'game.json combat'
                defense        = Get-JsonRequiredValue $combat 'playerDefense' 'game.json combat'
                move           = Get-JsonRequiredValue $combat 'playerMove' 'game.json combat'
                bodyLength     = Get-JsonRequiredValue $combat 'bodyLength' 'game.json combat'
                segmentHp      = Get-JsonRequiredValue $combat 'segmentHp' 'game.json combat'
                startingWeapon = [string](Get-JsonRequiredValue $combat 'playerWeapon' 'game.json combat')
            })
        }
        'global' {
            $combat = $script:Game.combat
            $where = 'game.json combat'
            return @([ordered]@{
                id                = 'default'
                enemyHp           = Get-JsonRequiredValue $combat 'enemyHp' $where
                enemyAttack       = Get-JsonRequiredValue $combat 'enemyAttack' $where
                enemyDefense      = Get-JsonRequiredValue $combat 'enemyDefense' $where
                enemyMove         = Get-JsonRequiredValue $combat 'enemyMove' $where
                enemyGold         = Get-JsonRequiredValue $combat 'enemyGold' $where
                enemyChargeTurns  = Get-JsonRequiredValue $combat 'enemyChargeTurns' $where
                bossHp            = Get-JsonRequiredValue $combat 'bossHp' $where
                bossAttack        = Get-JsonRequiredValue $combat 'bossAttack' $where
            })
        }
        'units' {
            $rows = New-Object System.Collections.ArrayList
            foreach ($unit in @($script:UnitsRoot.units)) {
                $id = [string]$unit.id
                $where = "units.json/$id"
                [void]$rows.Add([ordered]@{
                    id        = $id
                    nameKey   = [string](Get-JsonRequiredValue $unit 'nameKey' $where)
                    descKey   = Get-JsonOptionalString $unit 'descKey'
                    icon      = Get-JsonOptionalString $unit 'icon'
                    hp        = Get-JsonOptionalValue $unit 'hp'
                    attack    = Get-JsonOptionalValue $unit 'attack'
                    weapon    = [string](Get-JsonRequiredValue $unit 'weapon' $where)
                    size      = Get-JsonOptionalValue $unit 'size'
                    moveSpeed = Get-JsonRequiredValue $unit 'moveSpeed' $where
                    recovery  = Get-JsonRequiredValue $unit 'recovery' $where
                    behavior  = [string](Get-JsonRequiredValue $unit 'behavior' $where)
                })
            }
            return @($rows)
        }
        'weapons' {
            $rows = New-Object System.Collections.ArrayList
            foreach ($weapon in @($script:WeaponsRoot.weapons)) {
                $id = [string]$weapon.id
                $where = "weapons.json/$id"
                [void]$rows.Add([ordered]@{
                    id                 = $id
                    nameKey            = [string](Get-JsonRequiredValue $weapon 'nameKey' $where)
                    descKey            = Get-JsonOptionalString $weapon 'descKey'
                    icon               = Get-JsonOptionalString $weapon 'icon'
                    kind               = [string](Get-JsonRequiredValue $weapon 'kind' $where)
                    damage             = Get-JsonRequiredValue $weapon 'damage' $where
                    cooldown           = Get-JsonRequiredValue $weapon 'cooldown' $where
                    range              = Get-JsonRequiredValue $weapon 'range' $where
                    firePattern        = Get-JsonOptionalValue $weapon 'firePattern'
                    bulletCount        = Get-JsonOptionalValue $weapon 'bulletCount'
                    bulletType         = Get-JsonOptionalValue $weapon 'bulletType'
                    pierce             = Get-JsonOptionalValue $weapon 'pierce'
                    playerCellsPerTurn = Get-JsonOptionalValue $weapon 'playerCellsPerTurn'
                    canAttack          = Get-JsonOptionalValue $weapon 'canAttack'
                    hitCount           = Get-JsonOptionalValue $weapon 'hitCount'
                })
            }
            return @($rows)
        }
        'items' {
            $rows = New-Object System.Collections.ArrayList
            foreach ($item in @($script:ItemsRoot.items)) {
                $id = [string]$item.id
                $where = "items.json/$id"
                [void]$rows.Add([ordered]@{
                    id            = $id
                    nameKey       = [string](Get-JsonRequiredValue $item 'nameKey' $where)
                    descKey       = Get-JsonOptionalString $item 'descKey'
                    icon          = Get-JsonOptionalString $item 'icon'
                    kind          = [string](Get-JsonRequiredValue $item 'kind' $where)
                    amount        = Get-JsonOptionalValue $item 'amount'
                    durationTurns = Get-JsonOptionalValue $item 'durationTurns'
                })
            }
            return @($rows)
        }
        'equipment' {
            $rows = New-Object System.Collections.ArrayList
            foreach ($equipment in @($script:EquipmentRoot.equipment)) {
                $id = [string]$equipment.id
                $where = "equipment.json/$id"
                [void]$rows.Add([ordered]@{
                    id      = $id
                    nameKey = [string](Get-JsonRequiredValue $equipment 'nameKey' $where)
                    descKey = Get-JsonOptionalString $equipment 'descKey'
                    icon    = Get-JsonOptionalString $equipment 'icon'
                    attack  = Get-JsonRequiredValue $equipment 'attack' $where
                    defense = Get-JsonRequiredValue $equipment 'defense' $where
                })
            }
            return @($rows)
        }
        'progression' {
            # 图鉴占位：一行一个解锁项，type/nameKey/descKey 从 unlockPrices 与 weapons.json 推导。
            $rows = New-Object System.Collections.ArrayList
            foreach ($property in @($script:ProgressionRoot.unlockPrices.PSObject.Properties)) {
                $weaponId = [string]$property.Name
                $weapon = Find-Entity $script:WeaponsRoot.weapons $weaponId
                if ($null -eq $weapon) {
                    Fail "progression.json 的 unlockPrices 引用了未知武器 '$weaponId'"
                }
                $descKey = Get-JsonOptionalString $weapon 'descKey'
                if ([string]::IsNullOrWhiteSpace($descKey)) {
                    # 图鉴还没有自己的描述时，先用弓的描述占位。
                    $descKey = 'weapon.bow.desc'
                }
                if ($null -eq $property.Value) { Fail "progression.json 的 unlockPrices.$weaponId 没有价格" }
                [void]$rows.Add([ordered]@{
                    id      = $weaponId
                    type    = 'weapon'
                    nameKey = [string](Get-JsonRequiredValue $weapon 'nameKey' "weapons.json/$weaponId")
                    descKey = $descKey
                    icon    = Get-JsonOptionalString $weapon 'icon'
                    cost    = $property.Value
                    currency = 'metaGold'
                })
            }
            return @($rows)
        }
        default { Fail "内部错误：未知表 $($Table.Name)" }
    }
}

function Write-TuningTable($Table, $Rows) {
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add((Get-TableHeader $Table))
    foreach ($row in @($Rows)) {
        $cells = foreach ($column in $Table.Columns) {
            ConvertTo-CsvField (Get-CellText $row[$column.Name])
        }
        $lines.Add(($cells -join ','))
    }
    $text = ($lines -join "`r`n") + "`r`n"
    $path = Join-Path $script:TuningDir $Table.File
    [System.IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($true)))
}

function Read-TuningTable($Table) {
    $path = Join-Path $script:TuningDir $Table.File
    if (-not (Test-Path -LiteralPath $path)) {
        Fail "找不到 Content\data\tuning\$($Table.File)；先运行 .\tools\tuning.ps1 -Export"
    }

    $fileLines = [System.IO.File]::ReadAllLines($path, [System.Text.Encoding]::UTF8)
    if ($fileLines.Count -eq 0) { Fail "$($Table.File) 是空文件" }
    $headerLine = ([string]$fileLines[0]).TrimStart([char]0xFEFF).Trim()
    $expectedHeader = Get-TableHeader $Table
    if ($headerLine -ne $expectedHeader) {
        Fail "$($Table.File) 表头必须是 $expectedHeader（实际 '$headerLine'）"
    }

    $rawRows = @(Import-Csv -LiteralPath $path -Encoding UTF8)
    $rows = New-Object System.Collections.ArrayList
    $seen = @{}

    foreach ($raw in $rawRows) {
        $blank = $true
        foreach ($column in $Table.Columns) {
            if (([string]$raw.($column.Name)).Trim() -ne '') { $blank = $false; break }
        }
        if ($blank) { continue }

        $rawId = ([string]$raw.id).Trim()
        $idLabel = if ($rawId -eq '') { '<空 id>' } else { $rawId }
        $cells = [ordered]@{}
        foreach ($column in $Table.Columns) {
            $where = "$($Table.File)/$idLabel/$($column.Name)"
            $cells[$column.Name] = Convert-TuningCell $column ([string]$raw.($column.Name)) $where
        }

        $id = [string]$cells['id']
        if ($seen.ContainsKey($id)) { Fail "重复 id $($Table.File)/$id" }
        $seen[$id] = $true

        Assert-UiKey $cells['nameKey'] "$($Table.File)/$id"
        if ($Table.Columns | Where-Object { $_.Name -eq 'descKey' }) {
            Assert-UiKey $cells['descKey'] "$($Table.File)/$id"
        }

        # 实体表必须逐行对上 JSON 里已有的 id；progression 是图鉴占位，只校验格式。
        if ($Table.Name -ne 'progression') {
            $known = @(Get-KnownIds $Table.Name)
            if ($known -notcontains $id) {
                Fail "未知 id $($Table.Name)/$id（JSON 里没有这个 id）"
            }
        }

        switch ($Table.Name) {
            'characters' {
                $weapons = @(Get-WeaponIds)
                if ($weapons -notcontains $cells['startingWeapon']) {
                    Fail "$($Table.File)/$id/startingWeapon 引用了未知武器 '$($cells['startingWeapon'])'"
                }
            }
            'units' {
                $weapons = @(Get-WeaponIds)
                if ($weapons -notcontains $cells['weapon']) {
                    Fail "$($Table.File)/$id/weapon 引用了未知武器 '$($cells['weapon'])'"
                }
                $behaviors = @(Get-BehaviorIds)
                if ($behaviors -notcontains $cells['behavior']) {
                    Fail "$($Table.File)/$id/behavior 引用了未知行为树 '$($cells['behavior'])'"
                }
            }
            'progression' {
                if ([int]$cells['cost'] -lt 1) {
                    Fail "$($Table.File)/$id/cost 必须 >= 1（实际 $($cells['cost'])）"
                }
            }
        }

        [void]$rows.Add([pscustomobject]$cells)
    }

    if ($rows.Count -eq 0) { Fail "$($Table.File) 没有数据行" }

    if ($Table.Name -ne 'progression') {
        foreach ($knownId in @(Get-KnownIds $Table.Name)) {
            if (-not $seen.ContainsKey($knownId)) {
                Fail "$($Table.File) 缺少 id '$knownId' 的行"
            }
        }
    }
    if (($Table.Name -eq 'characters' -or $Table.Name -eq 'global') -and $rows.Count -ne 1) {
        Fail "$($Table.File) 必须只有一行（实际 $($rows.Count) 行）"
    }

    return @($rows)
}

function Read-AllTables {
    $result = @{}
    foreach ($table in $script:Tables) {
        $result[$table.Name] = @(Read-TuningTable $table)
    }
    return $result
}
