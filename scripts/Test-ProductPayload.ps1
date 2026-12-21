param([Parameter(Mandatory=$true)][string]$PublishDirectory, [string]$ManifestPath = '')
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$candidate = (Resolve-Path -LiteralPath $PublishDirectory).Path
[xml]$props = Get-Content -LiteralPath (Join-Path $repoRoot 'Directory.Build.props')
$version = [string]$props.Project.PropertyGroup.Version
$exe = Join-Path $candidate 'NetStucked.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Candidate executable is missing.' }
if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion.Split('+')[0] -ne $version) { throw 'Candidate version differs from source.' }
if (Get-ChildItem -LiteralPath $candidate -Recurse -Attributes ReparsePoint) { throw 'Candidate must not contain reparse points.' }
$files = @(Get-ChildItem -LiteralPath $candidate -Recurse -File)
$forbidden = @($files | Where-Object {
    $relative = [IO.Path]::GetRelativePath($candidate, $_.FullName)
    $relative -match '(^|[\\/])CollectorRuntime([\\/]|$)' -or
    $_.Name -match '^(python.*\.exe|Tmds\.Ssh\.dll|WebView2Loader\.dll|Microsoft\.Web\.WebView2\..*\.dll)$' -or
    $_.Extension -in @('.py','.pyc','.pyo')
})
if ($forbidden.Count) { throw ('Retired runtime files remain: ' + (($forbidden | Select-Object -ExpandProperty Name) -join ', ')) }
$deps = Get-Content -LiteralPath (Join-Path $candidate 'NetStucked.deps.json') -Raw | ConvertFrom-Json
if ($deps.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^(Tmds\.Ssh|Microsoft\.Web\.WebView2)/' }) { throw 'Retired production dependency remains in the runtime graph.' }
$ssh = @($deps.libraries.PSObject.Properties.Name | Where-Object { $_ -match '^SSH\.NET/' })
if ($ssh.Count -ne 1 -or $ssh[0] -ne 'SSH.NET/2026.0.0') { throw 'Unexpected Remote Diagnostics SSH dependency.' }
foreach ($name in 'Renci.SshNet.dll','BouncyCastle.Cryptography.dll','Resources/ThirdParty/SSH.NET-LICENSE.txt','Resources/ThirdParty/BouncyCastle-LICENSE.txt') {
    if (!(Test-Path -LiteralPath (Join-Path $candidate $name) -PathType Leaf)) { throw "Missing remote dependency: $name" }
}
foreach ($name in 'index.html','pcap.js','nat.js','app.js','capture.css') {
    $path = Join-Path $candidate "Capture/$name"
    $source = Join-Path $repoRoot "src/NetStucked.Desktop/Capture/$name"
    if (!(Test-Path -LiteralPath $path -PathType Leaf) -or (Get-FileHash $path).Hash -ne (Get-FileHash $source).Hash) {
        throw "Capture asset missing or differs from source: $name"
    }
}
$manifest = [ordered]@{
    Version = $version
    Commit = (git -C $repoRoot rev-parse HEAD)
    Files = $files.Count
    Bytes = [long](($files | Measure-Object Length -Sum).Sum)
    ForbiddenRuntimeFiles = 0
    Entries = @($files | Sort-Object FullName | ForEach-Object { [ordered]@{ Path=[IO.Path]::GetRelativePath($candidate,$_.FullName).Replace('\','/'); Bytes=$_.Length; Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() } })
}
if ($ManifestPath) { $manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ManifestPath -Encoding utf8 }
Write-Output "PASS $version product payload: $($manifest.Files) files, $($manifest.Bytes) bytes; Remote SSH.NET present, no retired runtimes."
