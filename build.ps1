param([switch]$Test, [string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $env:TEMP 'dqt-dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$vswherePath = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuildPath = $null
if (Test-Path -LiteralPath $vswherePath) { $msbuildPath = & $vswherePath -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1 }
if ($msbuildPath) { & $msbuildPath (Join-Path $projectRoot 'DqtGitManager.sln') /nologo /m:1 /nr:false /t:Build "/p:Configuration=$Configuration" /verbosity:minimal }
elseif (Get-Command dotnet -ErrorAction SilentlyContinue) { & dotnet msbuild (Join-Path $projectRoot 'DqtGitManager.sln') -nologo -m:1 -t:Build "-p:Configuration=$Configuration" -verbosity:minimal }
else { throw 'Install Visual Studio Build Tools (desktop .NET workload) or a .NET SDK, plus the .NET Framework 4.5 targeting pack.' }
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($Test) {
 & (Join-Path $projectRoot "tests\DqtGit.Tests\bin\$Configuration\DqtGit.Tests.exe")
 if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

