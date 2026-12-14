$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$compiler = Join-Path $PSScriptRoot 'inno/ISCC.exe'
$scriptFile = Join-Path $projectRoot 'installer/dafeiyu.iss'
$installDir = Join-Path $PSScriptRoot 'upgrade-smoke-1.0.1'
$dataDir = Join-Path $PSScriptRoot 'upgrade-data-1.0.1'
$results = [System.Collections.Generic.List[string]]::new()
function Check-Exit($process, $name) {
    if ($process.ExitCode -ne 0) { throw "$name 退出码：$($process.ExitCode)" }
    $results.Add("PASS $name")
}
New-Item -ItemType Directory -Force -Path $dataDir | Out-Null
$fixture = Get-ChildItem -LiteralPath $PSScriptRoot -Directory -Filter 'ui-test-*' | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'test-complete.signal') } | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($null -eq $fixture) { throw '先运行 ui-test.ps1 生成聊天记录测试数据' }
Copy-Item -LiteralPath (Join-Path $fixture.FullName 'chat.db') -Destination (Join-Path $dataDir 'chat.db')
$settings = Get-Content -LiteralPath (Join-Path $fixture.FullName 'settings.json') -Raw | ConvertFrom-Json
$settings.BaseUrl = 'https://api.deepseek.com'
$settings.Model = 'upgrade-fixture-model'
$settings.EncryptedKey = [Convert]::ToBase64String([System.Security.Cryptography.ProtectedData]::Protect([System.Text.Encoding]::UTF8.GetBytes('dummy-upgrade-key'), $null, [System.Security.Cryptography.DataProtectionScope]::CurrentUser))
$settings | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dataDir 'settings.json') -Encoding utf8
$env:DAFEIYU_DATA_DIR = $dataDir
try {
    & $compiler /Q /DTestInstall /DAppVersion=1.0.0 "/DPayloadPath=$projectRoot\dist\app-final" $scriptFile
    if ($LASTEXITCODE -ne 0) { throw 'v1 测试安装包编译失败' }
    & $compiler /Q /DTestInstall /DAppVersion=1.0.1 $scriptFile
    if ($LASTEXITCODE -ne 0) { throw 'v2 测试安装包编译失败' }
    foreach ($version in @('1.0.0', '1.0.1')) {
        $installer = Join-Path $PSScriptRoot "installer-test/Dafeiyu-Setup-$version-x64.exe"
        $process = Start-Process -FilePath $installer -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',"/DIR=$installDir",'/NOICONS','/TASKS=' -WindowStyle Hidden -Wait -PassThru
        Check-Exit $process "$version 测试目录安装"
        $fileVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $installDir 'Dafeiyu.exe')).FileVersion
        if (-not $fileVersion.StartsWith($version)) { throw '安装后的版本不匹配' }
        $process = Start-Process -FilePath (Join-Path $installDir 'Dafeiyu.exe') -ArgumentList '--smoke' -WindowStyle Hidden -Wait -PassThru
        Check-Exit $process "$version 安装后独立启动"
        $restored = Get-Content -LiteralPath (Join-Path $dataDir 'settings.json') -Raw | ConvertFrom-Json
        if ($restored.BaseUrl -ne $settings.BaseUrl -or $restored.Model -ne $settings.Model -or $restored.EncryptedKey -ne $settings.EncryptedKey) { throw '升级改变了 API 配置' }
        $actualHash = (Get-FileHash -LiteralPath (Join-Path $dataDir 'chat.db')).Hash
        $expectedHash = (Get-FileHash -LiteralPath (Join-Path $fixture.FullName 'chat.db')).Hash
        if ($actualHash -ne $expectedHash) { throw '升级改变了原聊天记录' }
    }
    $results.Add('PASS 1.0 到 1.0.1 修正版原位升级保留模型地址、名称、加密密钥与聊天记录')
    $process = Start-Process -FilePath (Join-Path $installDir 'unins000.exe') -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -WindowStyle Hidden -Wait -PassThru
    Check-Exit $process '升级后卸载'
    if (Test-Path -LiteralPath (Join-Path $installDir 'Dafeiyu.exe')) { throw '卸载未移除程序' }
    if (-not (Test-Path -LiteralPath (Join-Path $dataDir 'chat.db'))) { throw '卸载不应删除用户聊天记录' }
    $results.Add('PASS 卸载移除程序并保留聊天数据')
    $results.Add('RESULT 7 passed, 0 failed')
}
finally {
    $results | Set-Content -LiteralPath (Join-Path $projectRoot 'screenshots/sit-blink-fix/upgrade-results.txt') -Encoding utf8
    $results | Write-Output
    Remove-Item Env:DAFEIYU_DATA_DIR -ErrorAction SilentlyContinue
}
