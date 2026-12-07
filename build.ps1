$ErrorActionPreference = 'Stop'

$projectRoot = $PSScriptRoot
$project = Join-Path $projectRoot 'src\HearthstoneNetworkRescue\HearthstoneNetworkRescue.csproj'
$output = Join-Path $projectRoot 'artifacts\release'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'

if(-not (Test-Path -LiteralPath $vswhere))
{
	throw 'vswhere.exe was not found. Install Visual Studio 2022 Build Tools with MSBuild and the .NET Framework 4.7.2 targeting pack.'
}

$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
if(-not $msbuild)
{
	$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
}
if(-not $msbuild)
{
	throw 'MSBuild was not found.'
}

& $msbuild $project /restore /p:Configuration=Release /p:Platform=AnyCPU /nologo /v:minimal
if($LASTEXITCODE -ne 0)
{
	throw "MSBuild failed with exit code $LASTEXITCODE."
}

New-Item -ItemType Directory -Force -Path $output | Out-Null
$buildOutput = Join-Path $projectRoot 'src\HearthstoneNetworkRescue\bin\Release\net472'
Copy-Item -LiteralPath (Join-Path $buildOutput 'HearthstoneNetworkRescue.exe') -Destination $output -Force
Copy-Item -LiteralPath (Join-Path $buildOutput 'HearthstoneNetworkRescue.exe.config') -Destination $output -Force
Copy-Item -LiteralPath (Join-Path $buildOutput 'HearthstoneNetworkRescue.pdb') -Destination $output -Force

Get-FileHash -LiteralPath (Join-Path $output 'HearthstoneNetworkRescue.exe') -Algorithm SHA256 |
	Format-List Algorithm,Hash,Path

