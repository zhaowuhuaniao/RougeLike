<#
  export-demo.ps1 â€?make a trimmed *copy* of the project for a demo handout.

  Only the copy is trimmed: the working tree keeps Documents/, tools/ and the dev-only
  checks. The copy keeps what is needed to open and run the game.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root 'out\demo-source'

if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Path $target -Force | Out-Null

$excludeDirs = @('.git', 'Library', 'Logs', 'Temp', 'obj', 'UserSettings', 'out', 'Documents', 'tools', '.vs', '.idea')

function Copy-Tree([string]$from, [string]$to) {
    New-Item -ItemType Directory -Path $to -Force | Out-Null
    foreach ($item in Get-ChildItem $from -Force) {
        if ($item.PSIsContainer) {
            if ($excludeDirs -contains $item.Name) { continue }
            Copy-Tree $item.FullName (Join-Path $to $item.Name)
        } else {
            if ($item.Extension -in @('.csproj', '.sln', '.userprefs', '.suo')) { continue }
            Copy-Item $item.FullName (Join-Path $to $item.Name) -Force
        }
    }
}

Copy-Tree $root $target

# Keep the shared layer but drop its editor metadata noise.
$packages = Join-Path $target 'Packages\com.rougelike.core'
if (Test-Path $packages) { Write-Host "demo: shared layer kept at Packages/com.rougelike.core" }

$files = Get-ChildItem $target -Recurse -File
$bytes = ($files | Measure-Object Length -Sum).Sum
Write-Host "demo: wrote $($files.Count) files ($([math]::Round($bytes / 1MB, 2)) MB) to out/demo-source"
Write-Host 'demo: source tree was not modified'
exit 0
