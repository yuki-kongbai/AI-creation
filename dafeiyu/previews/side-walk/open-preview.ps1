$ErrorActionPreference = 'Stop'
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$env:DOTNET_ROOT = Join-Path $projectRoot 'tools/dotnet'
if (-not (Test-Path -LiteralPath (Join-Path $env:DOTNET_ROOT 'dotnet.exe'))) { $env:DOTNET_ROOT = Split-Path (Get-Command dotnet -ErrorAction Stop).Source -Parent }
$env:DOTNET_CLI_HOME = Join-Path $projectRoot 'tools/dotnet-home'
$env:APPDATA = Join-Path $projectRoot 'tools/appdata'
New-Item -ItemType Directory -Force -Path (Join-Path $projectRoot 'tools/feed') | Out-Null
& (Join-Path $env:DOTNET_ROOT 'dotnet.exe') build (Join-Path $PSScriptRoot 'WalkPreview.csproj') -c Release --configfile (Join-Path $projectRoot 'tools/NuGet.Config')
if ($LASTEXITCODE -ne 0) { throw '预览编译失败' }
Start-Process -FilePath (Join-Path $PSScriptRoot 'bin/Release/net10.0-windows/Dafeiyu.WalkPreview.exe') -ArgumentList $projectRoot -WindowStyle Hidden
