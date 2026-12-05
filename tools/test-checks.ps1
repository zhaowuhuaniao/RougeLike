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

Write-Host ""
if ($failed -eq 0) {
    Write-Host "TEST-CHECKS OK ($index cases)"
    exit 0
}
Write-Host "TEST-CHECKS FAILED ($failed/$index cases)"
exit 1
