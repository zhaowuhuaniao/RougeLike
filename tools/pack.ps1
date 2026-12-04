<#
  pack.ps1 — prepare a player build's content.

  Runs the content check first (a build with broken data must not ship), then mirrors
  Content/ into Assets/StreamingAssets/Content so ContentPaths finds it at runtime.
  The StreamingAssets copy is generated and git-ignored; the source stays in Content/.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'Content'
$target = Join-Path $root 'Assets\StreamingAssets\Content'

Write-Host 'pack: checking content...'
& (Join-Path $PSScriptRoot 'run-game.ps1') --check
if ($LASTEXITCODE -ne 0) {
    Write-Host 'pack: FAILED, content check did not pass'
    exit 1
}

if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Path $target -Force | Out-Null
Copy-Item (Join-Path $source '*') $target -Recurse -Force

$files = Get-ChildItem $target -Recurse -File
$bytes = ($files | Measure-Object Length -Sum).Sum
Write-Host "pack: copied $($files.Count) files ($([math]::Round($bytes / 1KB, 1)) KB) to Assets/StreamingAssets/Content"
exit 0
