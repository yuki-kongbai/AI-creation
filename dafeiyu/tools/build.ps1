param([switch]$Package)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot 'dotnet-home'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot 'packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:APPDATA = Join-Path $PSScriptRoot 'appdata'
$projectRoot = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'feed') | Out-Null
$sdk = Join-Path $PSScriptRoot 'dotnet/dotnet.exe'
if (-not (Test-Path -LiteralPath $sdk)) { $sdk = (Get-Command dotnet -ErrorAction Stop).Source }
& $sdk build (Join-Path $projectRoot 'src/Dafeiyu.csproj') -c Release --configfile (Join-Path $PSScriptRoot 'NuGet.Config')
if ($LASTEXITCODE -ne 0) { throw '编译失败' }
$env:DOTNET_ROOT = Split-Path $sdk -Parent
$testProcess = Start-Process -FilePath (Join-Path $projectRoot 'src/bin/Release/net10.0-windows/Dafeiyu.exe') -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($testProcess.ExitCode -ne 0) { throw '行为测试失败' }
if ($Package) {
    $reviewDirectory = Join-Path $projectRoot 'screenshots/sit-blink-fix'
    $artProcess = Start-Process -FilePath (Join-Path $projectRoot 'src/bin/Release/net10.0-windows/Dafeiyu.exe') -ArgumentList '--art-review',$reviewDirectory -WindowStyle Hidden -Wait -PassThru
    if ($artProcess.ExitCode -ne 0) { throw '动作与表情渲染失败，停止打包' }
    & python (Join-Path $PSScriptRoot 'check-artwork.py')
    if ($LASTEXITCODE -ne 0) { throw '坐姿或闭眼画面检查失败，停止打包' }
    [xml]$projectXml = Get-Content -LiteralPath (Join-Path $projectRoot 'src/Dafeiyu.csproj') -Raw
    $appVersion = [string]$projectXml.Project.PropertyGroup.Version
    $publishDirectory = Join-Path $projectRoot "dist/app-$appVersion"
    & $sdk publish (Join-Path $projectRoot 'src/Dafeiyu.csproj') -c Release -r win-x64 --self-contained true -o $publishDirectory --configfile (Join-Path $PSScriptRoot 'NuGet.Config')
    if ($LASTEXITCODE -ne 0) { throw '发布失败' }
    $compiler = Join-Path $PSScriptRoot 'inno/ISCC.exe'
    if (-not (Test-Path -LiteralPath $compiler)) {
        $installedCompiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue
        if ($null -ne $installedCompiler) { $compiler = $installedCompiler.Source }
        else {
            foreach ($candidate in @("${env:ProgramFiles(x86)}/Inno Setup 7/ISCC.exe", "${env:ProgramFiles(x86)}/Inno Setup 6/ISCC.exe", "$env:ProgramFiles/Inno Setup 7/ISCC.exe")) {
                if (Test-Path -LiteralPath $candidate) { $compiler = $candidate; break }
            }
        }
    }
    if (-not (Test-Path -LiteralPath $compiler)) { throw '请安装 Inno Setup，或将 ISCC.exe 加入 PATH。' }
    & $compiler /Q "/DAppVersion=$appVersion" "/DPayloadPath=$publishDirectory" (Join-Path $projectRoot 'installer/dafeiyu.iss')
    if ($LASTEXITCODE -ne 0) { throw '安装包构建失败' }
}
