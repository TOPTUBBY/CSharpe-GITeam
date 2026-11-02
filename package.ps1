param([string]$GitRoot = '', [switch]$ApplicationOnly, [string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
& (Join-Path $root 'build.ps1') -Configuration $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$name = "DQTGitManager-1.0.0-dev.1-$Configuration-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$destination = Join-Path $root "dist\$name"
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$outputFolder = Join-Path $root "src\DqtGit.App\bin\$Configuration"
foreach ($file in @('DqtGit.App.exe','DqtGit.App.exe.config','DqtGit.Core.dll','DqtGit.AskPass.exe','DqtGit.ProcessHost.exe','DqtGit.Updater.exe')) {
 Copy-Item -LiteralPath (Join-Path $outputFolder $file) -Destination $destination
}
Copy-Item -LiteralPath (Join-Path $outputFolder 'Themes') -Destination $destination -Recurse
foreach ($file in @('README.md','LICENSE','CHANGELOG.md')) { Copy-Item -LiteralPath (Join-Path $root $file) -Destination $destination }
Copy-Item -LiteralPath (Join-Path $root 'docs') -Destination $destination -Recurse
Copy-Item -LiteralPath (Join-Path $root 'third_party') -Destination $destination -Recurse
$gitVersion = 'not bundled'
$lfsVersion = 'not bundled'
if (!$ApplicationOnly) {
 if (!$GitRoot) { $gitExe = (Get-Command git -ErrorAction Stop).Source; $GitRoot = Split-Path (Split-Path $gitExe -Parent) -Parent }
 $GitRoot = (Resolve-Path -LiteralPath $GitRoot).Path
 if (!(Test-Path -LiteralPath (Join-Path $GitRoot 'cmd\git.exe'))) { throw 'GitRoot must contain cmd\git.exe.' }
 $gitDestination = Join-Path $destination 'tools\git'
 New-Item -ItemType Directory -Path $gitDestination -Force | Out-Null
 foreach ($dir in @('bin','cmd','mingw64','usr')) { Copy-Item -LiteralPath (Join-Path $GitRoot $dir) -Destination $gitDestination -Recurse }
 $etcDestination = Join-Path $gitDestination 'etc'
 New-Item -ItemType Directory -Path $etcDestination -Force | Out-Null
 foreach ($item in Get-ChildItem -LiteralPath (Join-Path $GitRoot 'etc')) {
  if ($item.Name -notin @('gitconfig','passwd','group','ssh')) { Copy-Item -LiteralPath $item.FullName -Destination $etcDestination -Recurse }
 }
 $portableConfig = @'
[core]
    symlinks = false
[http]
    sslBackend = schannel
'@
 [IO.File]::WriteAllText((Join-Path $etcDestination 'gitconfig'), $portableConfig, (New-Object Text.UTF8Encoding($false)))
 $gitVersion = & (Join-Path $gitDestination 'cmd\git.exe') --version
 if ($LASTEXITCODE -ne 0) { throw 'Packaged Git did not start.' }
 $lfsVersion = & (Join-Path $gitDestination 'cmd\git.exe') lfs version
 if ($LASTEXITCODE -ne 0) { throw 'Packaged Git LFS did not start.' }
}
$files = Get-ChildItem -LiteralPath $destination -Recurse -File | ForEach-Object {
 [PSCustomObject]@{ path = $_.FullName.Substring($destination.Length + 1).Replace('\','/'); size = $_.Length; sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
}
[PSCustomObject]@{version='1.0.0-dev.1';configuration=$Configuration;builtUtc=(Get-Date).ToUniversalTime().ToString('o');git=$gitVersion;lfs=$lfsVersion;files=@($files)} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $destination 'package-inventory.json') -Encoding UTF8
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipPath = "$destination.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($destination,$zipPath,[IO.Compression.CompressionLevel]::Optimal,$false)
Get-FileHash -LiteralPath $zipPath -Algorithm SHA256 | Select-Object Path,Hash
Write-Output "Portable folder: $destination"
