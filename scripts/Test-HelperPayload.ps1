param([Parameter(Mandatory=$true)][string]$PublishDirectory, [string]$OutputDirectory = '', [string]$Dotnet = 'dotnet')
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$candidate = (Resolve-Path -LiteralPath $PublishDirectory).Path
$qa = Join-Path $repoRoot 'tests/NetStucked.WindowsQa/bin/Release/net10.0-windows'
if (!(Test-Path -LiteralPath (Join-Path $qa 'NetStucked.WindowsQa.dll'))) { throw 'Build the Release QA project before checking the helper.' }
if (!$OutputDirectory) { $OutputDirectory = Join-Path $repoRoot ('artifacts/helper-preflight/' + [Guid]::NewGuid().ToString('N')) }
$output = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $output) { throw 'Choose a fresh helper-preflight output directory.' }
$runtime = Join-Path $output 'qa-runtime'
New-Item -ItemType Directory -Path $runtime -Force | Out-Null
Get-ChildItem -LiteralPath $qa -File | Copy-Item -Destination $runtime
foreach ($name in @('NetStucked.Core.dll','NetStucked.Infrastructure.dll')) { Copy-Item -LiteralPath (Join-Path $candidate $name) -Destination (Join-Path $runtime $name) -Force }
& $Dotnet (Join-Path $runtime 'NetStucked.WindowsQa.dll') --helper-payload-check (Join-Path $output 'evidence') $candidate
if ($LASTEXITCODE -ne 0) { throw 'The exact candidate helper failed production limits or isolated staging verification.' }
