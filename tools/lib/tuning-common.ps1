<#
  tuning-common.ps1 — 数值总表的 schema、默认中文 note 与通用小工具。
  由 tools/tuning.ps1 点源加载，不单独执行。
#>

# 表的固定顺序：导出按这个顺序写，Verify 也按这个顺序报告。
$script:CategoryOrder = @('combat', 'unit', 'weapon', 'item', 'equipment', 'progression', 'unlock')
$script:CombatFields = @(
    'playerHp', 'playerAttack', 'playerDefense', 'playerMove', 'playerWeapon',
    'enemyHp', 'enemyAttack', 'enemyDefense', 'enemyMove', 'enemyGold', 'enemyChargeTurns',
    'bossHp', 'bossAttack', 'bodyLength', 'segmentHp', 'regenPerTurn'
)
$script:UnitFields = @('hp', 'attack', 'weapon', 'size', 'moveSpeed', 'recovery')
$script:WeaponFields = @('damage', 'cooldown', 'range', 'bulletCount', 'pierce', 'playerCellsPerTurn')
$script:ItemFields = @('amount', 'durationTurns')
$script:EquipmentFields = @('attack', 'defense')
$script:ProgressionFields = @('perLevel', 'levelsPerStep', 'maxLevel')
$script:Fields = @{
    combat      = $script:CombatFields
    unit        = $script:UnitFields
    weapon      = $script:WeaponFields
    item        = $script:ItemFields
    equipment   = $script:EquipmentFields
    progression = $script:ProgressionFields
    unlock      = @('price')
}

# 字符串字段；其余可调字段一律按数字校验。
$script:StringFields = @('combat/playerWeapon', 'unit/weapon')
# 允许小数的字段；其余数字字段必须是整数，避免被模型里的 int 静默截断。
$script:FractionalFields = @('combat/regenPerTurn', 'unit/moveSpeed')

$script:DefaultNotes = @{
    'combat/playerHp'          = '玩家初始生命'
    'combat/playerAttack'      = '玩家基础攻击'
    'combat/playerDefense'     = '玩家基础防御'
    'combat/playerMove'        = '玩家每回合行动点（每点走一格）'
    'combat/playerWeapon'      = '玩家初始武器 id'
    'combat/enemyHp'           = '小怪生命'
    'combat/enemyAttack'       = '小怪攻击'
    'combat/enemyDefense'      = '小怪防御'
    'combat/enemyMove'         = '小怪移速（格/回合）'
    'combat/enemyGold'         = '小怪掉落金币'
    'combat/enemyChargeTurns'  = '敌人蓄力经过的环境阶段数'
    'combat/bossHp'            = 'Boss 生命（单位未覆写时使用）'
    'combat/bossAttack'        = 'Boss 攻击（单位未覆写时使用）'
    'combat/bodyLength'        = '初始蛇身长度（含蛇头）'
    'combat/segmentHp'         = '每节身体的独立生命'
    'combat/regenPerTurn'      = '每回合身体回血量'
    'unit/hp'                  = '生命覆写值（仅特殊单位）'
    'unit/attack'              = '攻击覆写值（仅特殊单位）'
    'unit/weapon'              = '使用的武器 id'
    'unit/size'                = '占格尺寸（2 表示 2x2）'
    'unit/moveSpeed'           = '移速（格/回合）'
    'unit/recovery'            = '出手后后摇的环境阶段数'
    'weapon/damage'            = '单次伤害'
    'weapon/cooldown'          = '冷却回合数'
    'weapon/range'             = '射程（格）'
    'weapon/bulletCount'       = '每次发射的子弹数'
    'weapon/pierce'            = '穿透次数'
    'weapon/playerCellsPerTurn'= '玩家子弹每回合推进格数'
    'item/amount'              = '数值（治疗量或增长节数）'
    'item/durationTurns'       = '持续回合数'
    'equipment/attack'         = '攻击加成'
    'equipment/defense'        = '防御加成'
    'progression/perLevel'     = '每级提升量'
    'progression/levelsPerStep'= '每多少级算一步'
    'progression/maxLevel'     = '最高等级'
    'unlock/price'             = '解锁价格（金币）'
}
function Fail([string]$Message) {
    Write-Host "ERROR: $Message" -ForegroundColor Red
    exit 1
}

function Show-Key($Row) {
    return "$($Row.Category)/$($Row.Id)/$($Row.Field)"
}

function Get-RowKey([string]$Category, [string]$Id, [string]$Field) {
    return "$Category|$Id|$Field"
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

function Test-IsScalar($Value) {
    return ($null -eq $Value -or $Value -is [string] -or $Value -is [bool] -or (Test-IsNumber $Value))
}

function Get-DefaultNote([string]$Category, [string]$Field) {
    $key = "$Category/$Field"
    if ($script:DefaultNotes.ContainsKey($key)) { return $script:DefaultNotes[$key] }
    if ($Category -eq 'progression' -and $Field -match '^price([1-9]\d*)$') {
        return "第 $($Matches[1]) 级价格（金币）"
    }
    return ''
}

function New-Row([string]$Category, [string]$Id, [string]$Field, $Value) {
    return [pscustomobject]@{
        Category = $Category
        Id       = $Id
        Field    = $Field
        Value    = $Value
        RawValue = $null
    }
}

