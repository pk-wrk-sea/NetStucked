param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
# This list never includes installed/user data, frozen release assets, source or Git.
$relativePaths = @('artifacts/official-100/publish-preview')
foreach ($project in @('src/NetStucked.Core','src/NetStucked.Infrastructure','src/NetStucked.Desktop','tests/NetStucked.Tests','tests/NetStucked.WindowsQa')) {
    $relativePaths += "$project/bin", "$project/obj"
}
$report = @()
foreach ($relative in $relativePaths) {
    $target = [IO.Path]::GetFullPath((Join-Path $repoRoot $relative))
    if (!$target.StartsWith($repoRoot + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw 'Cleanup target escaped the workspace.' }
    if (!(Test-Path -LiteralPath $target)) { continue }
    if ((Get-Item -LiteralPath $target).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Cleanup target is a reparse point.' }
    if (Get-ChildItem -LiteralPath $target -Recurse -Attributes ReparsePoint) { throw 'Cleanup subtree contains a reparse point.' }
    $files = @(Get-ChildItem -LiteralPath $target -Recurse -File)
    $entry = [pscustomobject]@{ Path=$target; Files=$files.Count; Bytes=[long](($files | Measure-Object Length -Sum).Sum); Removed=$false }
    if ($Apply) { Remove-Item -LiteralPath $target -Recurse -Force; $entry.Removed=$true }
    $report += $entry
}
$output = Join-Path $repoRoot 'artifacts/official-100'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$report | ConvertTo-Json -Depth 3 | Set-Content -LiteralPath (Join-Path $output $(if ($Apply) {'cleanup-applied.json'} else {'cleanup-plan.json'})) -Encoding utf8
$report | Select-Object Path,Files,Bytes,Removed
Write-Output "Generated files $($Apply ? 'removed' : 'planned'): $(($report | Measure-Object Bytes -Sum).Sum) bytes."
