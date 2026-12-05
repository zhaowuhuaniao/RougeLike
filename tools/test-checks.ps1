param(
    [string]$Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path,
    [string]$Harness = 'tools\ModelHarness\ModelHarness.csproj'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $Root $Harness
$content = Join-Path $Root 'Content'

Write-Host "test-checks: root=$Root"

# Build once so every case is fast.
& dotnet build $project -v q --nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'test-checks: harness build failed'; exit 2 }

function Invoke-Validate([string]$dir) {
    $output = & dotnet run --project $project --no-build -- --validate --content $dir 2>&1
    return ($output | Out-String)
}

function New-Case([string]$name, [string]$file, [scriptblock]$mutate, [string]$expect) {
    @{ Name = $name; File = $file; Mutate = $mutate; Expect = $expect }
}

function New-SourceCase([string]$name, [string]$file, [string]$pattern, [string]$replacement, [string]$expect) {
    @{ Name = $name; File = $file; Pattern = $pattern; Replacement = $replacement; Expect = $expect }
}

# 复制目录树到临时副本；逐层建父目录，Copy-Item 自己不会补中间层。
function Copy-Tree([string]$source, [string]$destination) {
    $parent = Split-Path -Parent $destination
    if (-not (Test-Path $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
    Copy-Item $source $destination -Recurse -Force
}

$replace = {
    param([string]$path, [string]$pattern, [string]$replacement)
    $text = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
    $updated = $text -replace $pattern, $replacement
    [IO.File]::WriteAllText($path, $updated, (New-Object System.Text.UTF8Encoding($false)))
}

$cases = @(
    (New-Case 'unknown-node-type' 'data/behaviors.json' { param($dir) & $replace (Join-Path $dir 'data/behaviors.json') '"type": "selector"' '"type": "parallel"' } 'unknown node type'),
    (New-Case 'unknown-skill' 'data/behaviors.json' { param($dir) & $replace (Join-Path $dir 'data/behaviors.json') '"skill": "skill\.charge"' '"skill": "skill.nope"' } 'unknown skill'),
    (New-Case 'unknown-predicate' 'data/behaviors.json' { param($dir) & $replace (Join-Path $dir 'data/behaviors.json') '"predicate": "can-charge"' '"predicate": "no-such-predicate"' } 'unknown predicate'),
    (New-Case 'missing-field' 'data/behaviors.json' { param($dir) & $replace (Join-Path $dir 'data/behaviors.json') '(?s)\{\s*"type"\s*:\s*"condition"\s*,\s*"predicate"\s*:\s*"can-charge"\s*\}' '{ "type": "condition" }' } "condition needs 'predicate'"),
    (New-Case 'reference-cycle' 'data/behaviors.json' {
        param($dir)
        $cycle = '{"trees":[{"id":"a","root":{"type":"ref","tree":"b"}},{"id":"b","root":{"type":"ref","tree":"a"}}]}'
        [IO.File]::WriteAllText((Join-Path $dir 'data/behaviors.json'), $cycle, (New-Object System.Text.UTF8Encoding($false)))
    } 'cycle'),
    (New-Case 'duplicate-unit-id' 'data/units.json' {
        param($dir)
        & $replace (Join-Path $dir 'data/units.json') '"id"\s*:\s*"unit_boss_b5"' '"id": "unit_boss_a5"'
    } 'duplicate unit id'),
    (New-Case 'unknown-behavior-ref' 'data/units.json' { param($dir) & $replace (Join-Path $dir 'data/units.json') '"behavior"\s*:\s*"tree\.boss_basic"' '"behavior": "tree.missing"' } 'unknown behavior'),
    (New-Case 'unit-missing-behavior' 'data/units.json' { param($dir) & $replace (Join-Path $dir 'data/units.json') ',\s*"behavior"\s*:\s*"tree\.enemy_basic"' '' } "needs 'behavior'"),
    (New-Case 'unit-bad-move-speed' 'data/units.json' { param($dir) & $replace (Join-Path $dir 'data/units.json') '"moveSpeed"\s*:\s*0\.5' '"moveSpeed": 0' } 'moveSpeed must be'),
    (New-Case 'unit-bad-recovery' 'data/units.json' { param($dir) & $replace (Join-Path $dir 'data/units.json') '"recovery"\s*:\s*2' '"recovery": -1' } 'recovery must be'),
    (New-Case 'level-references-missing-unit' 'data/levels.json' { param($dir) & $replace (Join-Path $dir 'data/levels.json') '"unit"\s*:\s*"unit_boss_a5"' '"unit": "unit_missing"' } 'references unknown unit'),
    (New-Case 'inline-enemy-fields-rejected' 'data/levels.json' { param($dir) & $replace (Join-Path $dir 'data/levels.json') '"unit"\s*:\s*"unit_sword"' '"unit": "unit_sword", "weapon": "wp_sword"' } "inline 'weapon'"),
    (New-Case 'enemy-missing-unit' 'data/levels.json' { param($dir) & $replace (Join-Path $dir 'data/levels.json') ',\s*"unit"\s*:\s*"unit_sword"' '' } "missing 'unit'"),
    (New-Case 'valid-content-passes' '' { param($dir) } 'OK')
)

$failed = 0
$index = 0
foreach ($case in $cases) {
    $index++
    $temp = Join-Path ([IO.Path]::GetTempPath()) ("rougelike-checks-" + [Guid]::NewGuid().ToString('N'))
    try {
        Copy-Item $content $temp -Recurse -Force
        if ($case.File -ne '') { & $case.Mutate $temp }

        $output = Invoke-Validate $temp
        $pass = if ($case.Expect -eq 'OK') {
            $output -match 'VALIDATE OK'
        } else {
            $output -match [regex]::Escape($case.Expect)
        }

        $actual = ($output -split "`n" | Where-Object { $_ -match 'VALIDATE (FAIL|OK)' } | Select-Object -First 1)
        if ($pass) {
            Write-Host ("[PASS] {0,-32} file={1,-22} expect='{2}'" -f $case.Name, $case.File, $case.Expect)
        } else {
            $failed++
            Write-Host ("[FAIL] {0,-32} file={1,-22} expect='{2}' actual='{3}'" -f $case.Name, $case.File, $case.Expect, ($actual -join ' '))
        }
    } finally {
        if (Test-Path $temp) { Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

# 源码改写用例：复制整棵源码树到系统临时目录，改坏一处纯函数后跑自检，
# 断言自检点名报错。它证明“跨关携带装备”的检查真的在测代码，而不是在测注释。
$sourceCases = @(
    (New-SourceCase 'carry-drops-equipment-detected' 'Assets/Model/Actors/RunCarry.cs' 'equipment\[i\] = body\.Segments\[i\]\.EquipmentId;' 'equipment[i] = null;' 'carry.capture-takes-hp-length-equipment'),
    (New-SourceCase 'recovery-broken-detected' 'Assets/Model/Levels/EnvironmentPhase.cs' 'enemy\.RecoverTurns = Math\.Max\(0, enemy\.Recovery\);' 'enemy.RecoverTurns = 0;' 'enemy.recovery-blocks-after-attack'),
    (New-SourceCase 'half-speed-broken-detected' 'Assets/Model/Levels/EnvironmentPhase.cs' 'enemy\.MovePoints = Math\.Min\(1\.0, enemy\.MovePoints \+ enemy\.MoveSpeed\);' 'enemy.MovePoints = 1.0;' 'enemy.half-speed-moves-every-other-turn'),
    (New-SourceCase 'move-turn-charges-detected' 'Assets/Model/Levels/EnvironmentPhase.cs' 'if \(!moved && EnemyTargeting\.CanHitPlayer\(_run, enemy\)\) StartCharge\(enemy\);' 'if (EnemyTargeting.CanHitPlayer(_run, enemy)) StartCharge(enemy);' 'enemy.no-charge-after-moving-into-range'),
    (New-SourceCase 'enemy-attack-event-missing-detected' 'Assets/Model/Levels/EnvironmentPhase.cs' 'Emit\(CombatEvent\.Attack\(enemy\.Id, targetId, target\)\);' '/* no attack event */' 'combat.events-order-and-kinds')
)

$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
foreach ($case in $sourceCases) {
    $index++
    $temp = Join-Path $tempRoot ('rougelike-source-checks-' + [Guid]::NewGuid().ToString('N'))
    try {
        foreach ($relative in @('Assets\Model', 'Packages\com.rougelike.core\Runtime', 'tools\ModelHarness', 'Content')) {
            Copy-Tree (Join-Path $Root $relative) (Join-Path $temp $relative)
        }

        # obj/ 是旧构建产物（含自动生成的 AssemblyInfo.cs，会与源文件重复），bin/ 同理，都不带进副本。
        $junk = Get-ChildItem (Join-Path $temp 'tools\ModelHarness') -Directory -Recurse -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -eq 'bin' -or $_.Name -eq 'obj' } |
            Sort-Object { $_.FullName.Length } -Descending
        foreach ($dir in $junk) { Remove-Item $dir.FullName -Recurse -Force -ErrorAction SilentlyContinue }

        $target = Join-Path $temp $case.File
        $text = [IO.File]::ReadAllText($target, [Text.Encoding]::UTF8)
        $mutated = $text -replace $case.Pattern, $case.Replacement
        if ($mutated -eq $text) { throw "mutation pattern not found in $($case.File)" }
        [IO.File]::WriteAllText($target, $mutated, (New-Object System.Text.UTF8Encoding($false)))

        $copyProject = Join-Path $temp 'tools\ModelHarness\ModelHarness.csproj'
        $output = (& dotnet run --project $copyProject -- --selftest --content (Join-Path $temp 'Content') --source $temp 2>&1 | Out-String)
        $exitCode = $LASTEXITCODE
        $pass = ($exitCode -ne 0) -and ($output -match [regex]::Escape($case.Expect))
        if ($pass) {
            Write-Host ("[PASS] {0,-32} file={1,-32} expect='{2}' exit={3}" -f $case.Name, $case.File, $case.Expect, $exitCode)
        } else {
            $failed++
            $actual = (($output -split "`n" | Where-Object { $_ -match 'FAIL|SELFTEST' } | Select-Object -First 2) -join ' ')
            Write-Host ("[FAIL] {0,-32} file={1,-32} expect='{2}' exit={3} actual='{4}'" -f $case.Name, $case.File, $case.Expect, $exitCode, $actual)
        }
    } catch {
        $failed++
        Write-Host ("[FAIL] {0,-32} {1}" -f $case.Name, $_.Exception.Message)
    } finally {
        # 无论成败都清理临时副本，绝不把改坏的代码留在磁盘上。
        if ($temp -and (Test-Path $temp) -and $temp.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

Write-Host ""
if ($failed -eq 0) {
    Write-Host "TEST-CHECKS OK ($index cases)"
    exit 0
}
Write-Host "TEST-CHECKS FAILED ($failed/$index cases)"
exit 1
