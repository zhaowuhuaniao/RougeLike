<#
  tuning-csv.ps1 — 数值总表 CSV 的导出行构建、读取与逐行校验。
  由 tools/tuning.ps1 点源加载。
#>

function ConvertTo-CsvField([string]$Text) {
    if ($null -eq $Text) { return '' }
    if ($Text -match '[",\r\n]') {
        return '"' + ($Text -replace '"', '""') + '"'
    }
    return $Text
}

function Get-ExpectedRows {
    $rows = New-Object System.Collections.ArrayList

    foreach ($field in $script:CombatFields) {
        $property = $script:Game.combat.PSObject.Properties[$field]
        if ($property -and $null -ne $property.Value) {
            [void]$rows.Add((New-Row 'combat' '' $field $property.Value))
        }
    }

    foreach ($category in @('unit', 'weapon', 'item', 'equipment')) {
        foreach ($entity in @(Get-Entities $category)) {
            $id = [string]$entity.id
            foreach ($field in $script:Fields[$category]) {
                $property = $entity.PSObject.Properties[$field]
                if ($property -and $null -ne $property.Value) {
                    [void]$rows.Add((New-Row $category $id $field $property.Value))
                }
            }
        }
    }

    foreach ($upgrade in @(Get-Entities 'progression')) {
        $id = [string]$upgrade.id
        foreach ($field in $script:ProgressionFields) {
            $property = $upgrade.PSObject.Properties[$field]
            if ($property -and $null -ne $property.Value) {
                [void]$rows.Add((New-Row 'progression' $id $field $property.Value))
            }
        }
        $priceProperty = $upgrade.PSObject.Properties['prices']
        if ($priceProperty) {
            $prices = @($priceProperty.Value)
            for ($i = 0; $i -lt $prices.Count; $i++) {
                [void]$rows.Add((New-Row 'progression' $id ("price" + ($i + 1)) $prices[$i]))
            }
        }
    }

    foreach ($property in @($script:ProgressionRoot.unlockPrices.PSObject.Properties)) {
        [void]$rows.Add((New-Row 'unlock' ([string]$property.Name) 'price' $property.Value))
    }

    return @($rows)
}

function Get-ExistingNotes {
    $notes = @{}
    if (-not (Test-Path -LiteralPath $script:CsvPath)) { return $notes }
    try {
        $rawRows = @(Import-Csv -LiteralPath $script:CsvPath -Encoding UTF8)
        foreach ($row in $rawRows) {
            $key = Get-RowKey ([string]$row.category).Trim() ([string]$row.id).Trim() ([string]$row.field).Trim()
            $note = [string]$row.note
            if (-not [string]::IsNullOrWhiteSpace($note)) { $notes[$key] = $note }
        }
    } catch {
        # 旧 CSV 坏了不该阻止重新导出；note 只是便利信息，丢了会回落到默认中文说明。
        return @{}
    }
    return $notes
}

function Convert-TuningValue([string]$Category, [string]$Id, [string]$Field, [string]$Raw) {
    $key = "$Category/$Field"
    if ($script:StringFields -contains $key) {
        if ([string]::IsNullOrWhiteSpace($Raw)) {
            Fail "字段 $Category/$Id/$Field 不能为空"
        }
        return $Raw
    }

    $number = [decimal]0
    if (-not [decimal]::TryParse($Raw, [System.Globalization.NumberStyles]::Float, $script:Invariant, [ref]$number)) {
        Fail "字段 $Category/$Id/$Field 需要数字，CSV 里是 '$Raw'"
    }
    if ($script:FractionalFields -notcontains $key -and $number -ne [decimal]::Truncate($number)) {
        Fail "字段 $Category/$Id/$Field 必须是整数，CSV 里是 '$Raw'"
    }
    if ($script:FractionalFields -contains $key) { return $number }
    if ($number -lt [int]::MinValue -or $number -gt [int]::MaxValue) {
        Fail "字段 $Category/$Id/$Field 超出整数范围：'$Raw'"
    }
    return [int]$number
}

function Read-TuningCsv {
    if (-not (Test-Path -LiteralPath $script:CsvPath)) {
        Fail "找不到 $($script:CsvPath)；先运行 .\tools\tuning.ps1 -Export"
    }

    $headerLine = Get-Content -LiteralPath $script:CsvPath -TotalCount 1 -Encoding UTF8
    if ($null -eq $headerLine) { Fail 'tuning.csv 是空文件' }
    $headerLine = ([string]$headerLine).TrimStart([char]0xFEFF).Trim()
    if ($headerLine -ne 'category,id,field,value,note') {
        Fail "tuning.csv 表头必须是 category,id,field,value,note（实际 '$headerLine'）"
    }

    $rawRows = @(Import-Csv -LiteralPath $script:CsvPath -Encoding UTF8)
    if ($rawRows.Count -eq 0) { Fail 'tuning.csv 没有数据行' }

    $rows = New-Object System.Collections.ArrayList
    $seen = @{}
    $priceRowsById = @{}
    $maxLevelById = @{}

    foreach ($raw in $rawRows) {
        $category = ([string]$raw.category).Trim()
        $id = ([string]$raw.id).Trim()
        $field = ([string]$raw.field).Trim()
        $rawValue = ([string]$raw.value).Trim()

        if (-not $script:Fields.ContainsKey($category)) {
            Fail "未知 category '$category'（合法值：$($script:CategoryOrder -join ', ')）"
        }
        if ($category -eq 'combat') {
            if ($id -ne '') { Fail "combat 的 id 必须留空（实际 '$id'）" }
        } elseif ($id -eq '') {
            Fail "$category 的行必须填写 id"
        }

        $isPrice = ($category -eq 'progression' -and $field -match '^price([1-9]\d*)$')
        if (-not $isPrice -and ($script:Fields[$category] -notcontains $field)) {
            Fail "未知字段 $category/$id/$field"
        }
        if ($id -ne '' -and @(Get-KnownIds $category) -notcontains $id) {
            Fail "未知 id $category/$id"
        }
        if ($rawValue -eq '') { Fail "字段 $category/$id/$field 的 value 为空" }

        $value = Convert-TuningValue $category $id $field $rawValue
        $key = Get-RowKey $category $id $field
        if ($seen.ContainsKey($key)) { Fail "重复行 $category/$id/$field" }
        $seen[$key] = $true

        $row = New-Row $category $id $field $value
        $row.RawValue = $rawValue
        [void]$rows.Add($row)

        if ($isPrice) {
            if (-not $priceRowsById.ContainsKey($id)) {
                $priceRowsById[$id] = New-Object System.Collections.ArrayList
            }
            [void]$priceRowsById[$id].Add($row)
        }
        if ($category -eq 'progression' -and $field -eq 'maxLevel') {
            $maxLevelById[$id] = [int]$value
        }
    }

    # 价格数组必须从 price1 开始、连续、条数与 maxLevel 相同，否则写回的 JSON 过不了模型校验。
    $progressIds = @($rows | Where-Object { $_.Category -eq 'progression' } | ForEach-Object { $_.Id } | Select-Object -Unique)
    foreach ($upgradeId in $progressIds) {
        $upgrade = @(Get-Entities 'progression') | Where-Object { [string]$_.id -eq $upgradeId } | Select-Object -First 1
        if (-not $upgrade) { Fail "未知 id progression/$upgradeId" }

        if ($maxLevelById.ContainsKey($upgradeId)) {
            $maxLevel = [int]$maxLevelById[$upgradeId]
        } elseif ($upgrade.PSObject.Properties['maxLevel']) {
            $maxLevel = [int]$upgrade.maxLevel
        } else {
            Fail "progression/$upgradeId 缺少 maxLevel"
        }
        if ($maxLevel -lt 1) { Fail "progression/${upgradeId}: maxLevel 必须 >= 1" }

        if (-not $priceRowsById.ContainsKey($upgradeId)) {
            Fail "progression/${upgradeId}: 缺少价格行 price1..price$maxLevel"
        }
        $priceRows = @($priceRowsById[$upgradeId])
        $indices = @($priceRows | ForEach-Object { [int]($_.Field -replace '^price', '') } | Sort-Object)
        if ($indices.Count -ne $maxLevel) {
            Fail "progression/${upgradeId}: 价格行数 $($indices.Count) 与 maxLevel $maxLevel 不一致（price1..price$maxLevel 必须连续且齐全）"
        }
        for ($i = 1; $i -le $maxLevel; $i++) {
            if ($indices[$i - 1] -ne $i) {
                Fail "progression/${upgradeId}: 价格编号不连续（第 $i 个是 price$($indices[$i - 1])）"
            }
        }
        foreach ($priceRow in $priceRows) {
            if ([int]$priceRow.Value -lt 1) {
                Fail "progression/${upgradeId}/$($priceRow.Field): 价格必须 >= 1"
            }
        }
    }

    return @($rows)
}

