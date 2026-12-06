<#
  tuning-common.ps1 — 七张数值宽表的 schema、列类型与通用小工具。
  由 tools/tuning.ps1 点源加载，不单独执行。

  列顺序与列类型只在这里定义一次，Export / Apply / Verify 共用同一份定义；
  改表结构时只改这里，避免三处各写一份列名。
#>

$script:Invariant = [System.Globalization.CultureInfo]::InvariantCulture
$script:TuningDir = Join-Path $script:DataDir 'tuning'

function New-TuningColumn([string]$Name, [string]$Type, [bool]$Required, [string[]]$Allowed = @()) {
    return [pscustomobject]@{
        Name     = $Name
        Type     = $Type
        Required = $Required
        Allowed  = $Allowed
    }
}

function New-TuningTable([string]$Name, $Columns) {
    return [pscustomobject]@{
        Name    = $Name
        File    = "$Name.csv"
        Columns = @($Columns)
    }
}

# 表顺序就是导出、校验与报告的顺序。
$script:Tables = @(
    (New-TuningTable 'characters' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'hp' 'int' $false),
        (New-TuningColumn 'defense' 'int' $false),
        (New-TuningColumn 'move' 'int' $false),
        (New-TuningColumn 'bodyLength' 'int' $false),
        (New-TuningColumn 'segmentHp' 'int' $false),
        (New-TuningColumn 'startingWeapon' 'string' $true)
    )),
    (New-TuningTable 'units' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'hp' 'int' $false),
        (New-TuningColumn 'attack' 'int' $false),
        (New-TuningColumn 'weapon' 'string' $true),
        (New-TuningColumn 'size' 'int' $false),
        (New-TuningColumn 'moveSpeed' 'number' $false),
        (New-TuningColumn 'recovery' 'int' $false),
        (New-TuningColumn 'behavior' 'string' $true)
    )),
    (New-TuningTable 'weapons' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'kind' 'enum' $true @('melee', 'ranged')),
        (New-TuningColumn 'damage' 'int' $false),
        (New-TuningColumn 'cooldown' 'int' $false),
        (New-TuningColumn 'range' 'int' $false),
        (New-TuningColumn 'firePattern' 'enum' $false @('burst', 'spread', 'radial')),
        (New-TuningColumn 'bulletCount' 'int' $false),
        (New-TuningColumn 'bulletType' 'enum' $false @('projectile', 'laser', 'chain')),
        (New-TuningColumn 'pierce' 'int' $false),
        (New-TuningColumn 'playerCellsPerTurn' 'int' $false),
        (New-TuningColumn 'canAttack' 'bool' $false),
        (New-TuningColumn 'hitCount' 'int' $false)
    )),
    (New-TuningTable 'items' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'kind' 'enum' $true @('heal', 'extraAction', 'grow', 'attack')),
        (New-TuningColumn 'amount' 'int' $false),
        (New-TuningColumn 'durationTurns' 'int' $false)
    )),
    (New-TuningTable 'equipment' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'attack' 'int' $false),
        (New-TuningColumn 'defense' 'int' $false)
    )),
    (New-TuningTable 'global' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'enemyHp' 'int' $false),
        (New-TuningColumn 'enemyAttack' 'int' $false),
        (New-TuningColumn 'enemyDefense' 'int' $false),
        (New-TuningColumn 'enemyMove' 'int' $false),
        (New-TuningColumn 'enemyGold' 'int' $false),
        (New-TuningColumn 'enemyChargeTurns' 'int' $false),
        (New-TuningColumn 'bossHp' 'int' $false),
        (New-TuningColumn 'bossAttack' 'int' $false)
    )),
    (New-TuningTable 'progression' @(
        (New-TuningColumn 'id' 'string' $true),
        (New-TuningColumn 'type' 'string' $true),
        (New-TuningColumn 'nameKey' 'string' $true),
        (New-TuningColumn 'descKey' 'string' $false),
        (New-TuningColumn 'icon' 'path' $false),
        (New-TuningColumn 'cost' 'int' $true),
        (New-TuningColumn 'currency' 'string' $true)
    ))
)

$script:TableByName = @{}
foreach ($table in $script:Tables) { $script:TableByName[$table.Name] = $table }

function Fail([string]$Message) {
    Write-Host "ERROR: $Message" -ForegroundColor Red
    exit 1
}


function Get-TableHeader($Table) {
    return (($Table.Columns | ForEach-Object { $_.Name }) -join ',')
}

function Get-CharacterBlock {
    if (-not $script:Game.PSObject.Properties['character']) {
        Fail 'game.json 缺少 character 块（id / nameKey / descKey）'
    }
    $character = $script:Game.character
    if ([string]::IsNullOrWhiteSpace([string]$character.id)) { Fail 'game.json character.id 不能为空' }
    return $character
}

function Get-KnownIds([string]$TableName) {
    switch ($TableName) {
        'characters' { return @([string]((Get-CharacterBlock).id)) }
        'units' { return @($script:UnitsRoot.units | ForEach-Object { [string]$_.id }) }
        'weapons' { return @($script:WeaponsRoot.weapons | ForEach-Object { [string]$_.id }) }
        'items' { return @($script:ItemsRoot.items | ForEach-Object { [string]$_.id }) }
        'equipment' { return @($script:EquipmentRoot.equipment | ForEach-Object { [string]$_.id }) }
        'global' { return @('default') }
        default { return @() }
    }
}

function Test-IsNumber($Value) {
    return ($Value -is [int] -or $Value -is [long] -or $Value -is [int16] -or
        $Value -is [byte] -or $Value -is [sbyte] -or $Value -is [uint16] -or
        $Value -is [uint32] -or $Value -is [uint64] -or $Value -is [decimal] -or
        $Value -is [double] -or $Value -is [single])
}

function Get-NumberText($Value) {
    if ($Value -is [decimal]) { return $Value.ToString($script:Invariant) }
    if ($Value -is [double] -or $Value -is [single]) {
        $number = [double]$Value
        if ([double]::IsNaN($number) -or [double]::IsInfinity($number)) {
            throw 'JSON 不支持 NaN/Infinity'
        }
        return $number.ToString('R', $script:Invariant)
    }
    return [System.Convert]::ToString($Value, $script:Invariant)
}

function Format-DisplayValue($Value) {
    if ($null -eq $Value) { return '<missing>' }
    if ($Value -is [string]) { return $Value }
    if (Test-IsNumber $Value) { return Get-NumberText $Value }
    return [string]$Value
}

function Test-SameValue($Left, $Right) {
    if ($Left -is [string] -or $Right -is [string]) {
        return ([string]$Left -ceq [string]$Right)
    }
    return ([double]$Left -eq [double]$Right)
}

# icon 必须写成相对仓库根的路径（例如 Content/art/apple.png），且文件真实存在；
# 相对路径的基准是仓库根，不是当前工作目录。
function Assert-IconExists([string]$Icon, [string]$Where) {
    if ([string]::IsNullOrWhiteSpace($Icon)) { return }
    if ([System.IO.Path]::IsPathRooted($Icon)) {
        Fail "$Where 的 icon 必须是相对仓库根的路径（实际 '$Icon'）"
    }
    $rootFull = [System.IO.Path]::GetFullPath($script:Root).TrimEnd([char]'\') + '\'
    $full = [System.IO.Path]::GetFullPath((Join-Path $script:Root $Icon))
    if (-not $full.StartsWith($rootFull, [System.StringComparison]::OrdinalIgnoreCase)) {
        Fail "$Where 的 icon 跑出了仓库根：'$Icon'"
    }
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
        Fail "$Where 的 icon 路径不存在：'$Icon'（相对仓库根）"
    }
}

# 空单元格返回 $null（表示“不修改/不比较”）；必填列的空单元格在这里就报错。
function Convert-TuningCell($Column, [string]$Raw, [string]$Where) {
    $text = ([string]$Raw).Trim()
    if ($text -eq '') {
        if ($Column.Required) { Fail "$Where 不能为空" }
        return $null
    }
    switch ($Column.Type) {
        'string' { return $text }
        'path' {
            Assert-IconExists $text $Where
            return $text
        }
        'int' {
            $value = 0
            if (-not [int]::TryParse($text, [System.Globalization.NumberStyles]::Integer, $script:Invariant, [ref]$value)) {
                Fail "$Where 需要整数，CSV 里是 '$text'"
            }
            return $value
        }
        'number' {
            $value = [decimal]0
            if (-not [decimal]::TryParse($text, [System.Globalization.NumberStyles]::Float, $script:Invariant, [ref]$value)) {
                Fail "$Where 需要数字，CSV 里是 '$text'"
            }
            return $value
        }
        'enum' {
            if ($Column.Allowed -notcontains $text) {
                Fail "$Where 只能是 $($Column.Allowed -join ' / ')，CSV 里是 '$text'"
            }
            return $text
        }
        'bool' {
            if ($text -eq 'true') { return $true }
            if ($text -eq 'false') { return $false }
            Fail "$Where 只能是 true / false，CSV 里是 '$text'"
        }
        default { Fail "内部错误：未知列类型 $($Column.Type)" }
    }
}

function Get-UiTranslations {
    $path = Join-Path $script:Root 'Content\i18n\ui.csv'
    if (-not (Test-Path -LiteralPath $path)) { Fail "缺少 $path" }
    $map = @{}
    foreach ($row in @(Import-Csv -LiteralPath $path -Encoding UTF8)) {
        $key = ([string]$row.key).Trim()
        if ($key -eq '') { continue }
        $map[$key] = $row
    }
    return $map
}

function Assert-UiKey([string]$Key, [string]$Where) {
    if ([string]::IsNullOrWhiteSpace($Key)) { return }
    if (-not $script:UiTranslations.ContainsKey($Key)) {
        Fail "$Where 引用的文案 key '$Key' 不在 Content\i18n\ui.csv"
    }
    $row = $script:UiTranslations[$Key]
    foreach ($language in @('zh', 'en')) {
        if ([string]::IsNullOrWhiteSpace([string]$row.$language)) {
            Fail "Content\i18n\ui.csv 的 '$Key' 缺少 '$language' 文案"
        }
    }
}
