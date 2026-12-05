<#
  tuning-json.ps1 — 读写 Content/data/*.json：2 空格缩进、UTF-8、保留中文，
  并按原始属性顺序保留 CSV 未覆盖的字段。由 tools/tuning.ps1 点源加载。
#>

function ConvertTo-JsonString([string]$Text) {
    if ($null -eq $Text) { return '""' }
    $builder = New-Object System.Text.StringBuilder
    [void]$builder.Append([char]34)
    foreach ($ch in $Text.ToCharArray()) {
        $code = [int]$ch
        if ($ch -eq [char]34) { [void]$builder.Append('\"') }
        elseif ($ch -eq [char]92) { [void]$builder.Append('\\') }
        elseif ($code -eq 8) { [void]$builder.Append('\b') }
        elseif ($code -eq 9) { [void]$builder.Append('\t') }
        elseif ($code -eq 10) { [void]$builder.Append('\n') }
        elseif ($code -eq 12) { [void]$builder.Append('\f') }
        elseif ($code -eq 13) { [void]$builder.Append('\r') }
        elseif ($code -lt 32) { [void]$builder.Append(('\u{0:x4}' -f $code)) }
        else { [void]$builder.Append($ch) }
    }
    [void]$builder.Append([char]34)
    return $builder.ToString()
}

function Add-JsonIndent($Builder, [int]$Level) {
    [void]$Builder.Append(' ' * (2 * $Level))
}

function Test-IsJsonScalar($Value) {
    return ($null -eq $Value -or $Value -is [string] -or $Value -is [bool] -or (Test-IsNumber $Value))
}

function Write-JsonObject($Object, [int]$Level, $Builder) {
    $properties = @($Object.PSObject.Properties)
    if ($properties.Count -eq 0) { [void]$Builder.Append('{}'); return }
    [void]$Builder.Append("{`n")
    for ($i = 0; $i -lt $properties.Count; $i++) {
        Add-JsonIndent $Builder ($Level + 1)
        [void]$Builder.Append((ConvertTo-JsonString $properties[$i].Name))
        [void]$Builder.Append(': ')
        Write-JsonValue $properties[$i].Value ($Level + 1) $Builder
        if ($i -lt $properties.Count - 1) { [void]$Builder.Append(',') }
        [void]$Builder.Append("`n")
    }
    Add-JsonIndent $Builder $Level
    [void]$Builder.Append('}')
}

function Write-JsonArray($Array, [int]$Level, $Builder) {
    $items = @($Array)
    if ($items.Count -eq 0) { [void]$Builder.Append('[]'); return }
    # 纯标量数组（例如 prices）保持单行，既好读也避免无意义的换行 diff。
    $allScalars = $true
    foreach ($item in $items) {
        if (-not (Test-IsJsonScalar $item)) { $allScalars = $false; break }
    }
    if ($allScalars) {
        [void]$Builder.Append('[')
        for ($i = 0; $i -lt $items.Count; $i++) {
            if ($i -gt 0) { [void]$Builder.Append(', ') }
            Write-JsonValue $items[$i] $Level $Builder
        }
        [void]$Builder.Append(']')
        return
    }
    [void]$Builder.Append("[`n")
    for ($i = 0; $i -lt $items.Count; $i++) {
        Add-JsonIndent $Builder ($Level + 1)
        Write-JsonValue $items[$i] ($Level + 1) $Builder
        if ($i -lt $items.Count - 1) { [void]$Builder.Append(',') }
        [void]$Builder.Append("`n")
    }
    Add-JsonIndent $Builder $Level
    [void]$Builder.Append(']')
}

function Write-JsonDictionary($Dictionary, [int]$Level, $Builder) {
    $keys = @($Dictionary.Keys)
    if ($keys.Count -eq 0) { [void]$Builder.Append('{}'); return }
    [void]$Builder.Append("{`n")
    for ($i = 0; $i -lt $keys.Count; $i++) {
        Add-JsonIndent $Builder ($Level + 1)
        [void]$Builder.Append((ConvertTo-JsonString ([string]$keys[$i])))
        [void]$Builder.Append(': ')
        Write-JsonValue $Dictionary[$keys[$i]] ($Level + 1) $Builder
        if ($i -lt $keys.Count - 1) { [void]$Builder.Append(',') }
        [void]$Builder.Append("`n")
    }
    Add-JsonIndent $Builder $Level
    [void]$Builder.Append('}')
}

function Write-JsonValue($Value, [int]$Level, $Builder) {
    if ($null -eq $Value) { [void]$Builder.Append('null'); return }
    if ($Value -is [string]) {
        [void]$Builder.Append((ConvertTo-JsonString ([string]$Value)))
        return
    }
    if ($Value -is [bool]) {
        [void]$Builder.Append($(if ($Value) { 'true' } else { 'false' }))
        return
    }
    if (Test-IsNumber $Value) {
        [void]$Builder.Append((Get-NumberText $Value))
        return
    }
    if ($Value -is [System.Collections.IDictionary]) {
        Write-JsonDictionary $Value $Level $Builder
        return
    }
    if ($Value -is [System.Collections.IEnumerable]) {
        Write-JsonArray $Value $Level $Builder
        return
    }
    Write-JsonObject $Value $Level $Builder
}

function Write-JsonFile([string]$Name, $Object) {
    $path = Join-Path $script:DataDir $Name
    $builder = New-Object System.Text.StringBuilder
    Write-JsonValue $Object 0 $builder
    [void]$builder.Append("`n")
    [System.IO.File]::WriteAllText($path, $builder.ToString(), (New-Object System.Text.UTF8Encoding($false)))
}

function Read-JsonFile([string]$Name) {
    $path = Join-Path $script:DataDir $Name
    if (-not (Test-Path -LiteralPath $path)) { Fail "缺少内容文件 $path" }
    $text = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
    try {
        return ($text | ConvertFrom-Json)
    } catch {
        Fail "$Name 不是合法 JSON：$($_.Exception.Message)"
    }
}

function Load-Content {
    $script:Game = Read-JsonFile 'game.json'
    $script:UnitsRoot = Read-JsonFile 'units.json'
    $script:WeaponsRoot = Read-JsonFile 'weapons.json'
    $script:ItemsRoot = Read-JsonFile 'items.json'
    $script:EquipmentRoot = Read-JsonFile 'equipment.json'
    $script:ProgressionRoot = Read-JsonFile 'progression.json'
    $script:BehaviorsRoot = Read-JsonFile 'behaviors.json'

    if (-not $script:Game.PSObject.Properties['combat']) { Fail 'game.json 缺少 combat 块' }
    if (-not $script:UnitsRoot.PSObject.Properties['units']) { Fail 'units.json 缺少 units 数组' }
    if (-not $script:WeaponsRoot.PSObject.Properties['weapons']) { Fail 'weapons.json 缺少 weapons 数组' }
    if (-not $script:ItemsRoot.PSObject.Properties['items']) { Fail 'items.json 缺少 items 数组' }
    if (-not $script:EquipmentRoot.PSObject.Properties['equipment']) { Fail 'equipment.json 缺少 equipment 数组' }
    if (-not $script:ProgressionRoot.PSObject.Properties['upgrades']) { Fail 'progression.json 缺少 upgrades 数组' }
    if (-not $script:ProgressionRoot.PSObject.Properties['unlockPrices']) { Fail 'progression.json 缺少 unlockPrices 对象' }
    if (-not $script:BehaviorsRoot.PSObject.Properties['trees']) { Fail 'behaviors.json 缺少 trees 数组' }

    $script:UiTranslations = Get-UiTranslations
}

function Get-WeaponIds {
    return @($script:WeaponsRoot.weapons | ForEach-Object { [string]$_.id })
}

function Get-BehaviorIds {
    return @($script:BehaviorsRoot.trees | ForEach-Object { [string]$_.id })
}

# 按 id 在 JSON 数组里找实体；找不到返回 $null。
function Find-Entity($Collection, [string]$Id) {
    foreach ($entity in @($Collection)) {
        if ([string]$entity.id -eq $Id) { return $entity }
    }
    return $null
}

function Set-JsonProperty($Object, [string]$Name, $Value) {
    $property = $Object.PSObject.Properties[$Name]
    if ($property) {
        $property.Value = $Value
    } else {
        Add-Member -InputObject $Object -MemberType NoteProperty -Name $Name -Value $Value
    }
}

function Remove-JsonProperty($Object, [string]$Name) {
    if ($Object.PSObject.Properties[$Name]) {
        $Object.PSObject.Properties.Remove($Name)
    }
}

# 只写非空值：空单元格表示“保持 JSON 原值”。
function Set-JsonPropertyIfPresent($Object, [string]$Name, $Value) {
    if ($null -ne $Value) { Set-JsonProperty $Object $Name $Value }
}
