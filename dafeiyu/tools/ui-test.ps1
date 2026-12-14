$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$projectRoot = Split-Path $PSScriptRoot -Parent
$testDir = Join-Path $projectRoot ('tools/ui-test-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDir | Out-Null
$env:DAFEIYU_DATA_DIR = $testDir
$env:DOTNET_ROOT = Join-Path $PSScriptRoot 'dotnet'
if (-not (Test-Path -LiteralPath (Join-Path $env:DOTNET_ROOT 'dotnet.exe'))) { $env:DOTNET_ROOT = Split-Path (Get-Command dotnet -ErrorAction Stop).Source -Parent }
$fixture = Start-Process -FilePath (Get-Command python).Source -ArgumentList @((Join-Path $PSScriptRoot 'mock-model.py'), $testDir) -WindowStyle Hidden -PassThru
$app = $null
function Find-Element($root, $property, $value) {
    $condition = [System.Windows.Automation.PropertyCondition]::new($property, $value)
    if ($null -ne $app) { $condition = [System.Windows.Automation.AndCondition]::new($condition, [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, [int]$app.Id)) }
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}
function Wait-Element($root, $property, $value) {
    for ($i = 0; $i -lt 60; $i++) {
        $element = Find-Element $root $property $value
        if ($null -ne $element) { return $element }
        Start-Sleep -Milliseconds 100
    }
    throw "找不到界面控件：$value"
}
function Click-Button($root, $name) {
    $button = Wait-Element $root ([System.Windows.Automation.AutomationElement]::NameProperty) $name
    $pattern = $button.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
}
function Set-Text($root, $id, $value) {
    $element = Wait-Element $root ([System.Windows.Automation.AutomationElement]::AutomationIdProperty) $id
    $pattern = $element.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
    $pattern.SetValue($value)
}
function Select-Tab($root, $name) {
    $tab = Wait-Element $root ([System.Windows.Automation.AutomationElement]::NameProperty) $name
    $tab.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
}
function Get-PetWindow($desktop, $processId) {
    $conditions = [System.Windows.Automation.AndCondition]::new(@(
        [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::NameProperty, '大肥鱼'),
        [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window),
        [System.Windows.Automation.PropertyCondition]::new([System.Windows.Automation.AutomationElement]::ProcessIdProperty, [int]$processId)
    ))
    return $desktop.FindFirst([System.Windows.Automation.TreeScope]::Children, $conditions)
}
function Read-ChatCount($database) {
    $count = & python -c "import sqlite3,sys,pathlib; c=sqlite3.connect(pathlib.Path(sys.argv[1]).as_uri()+'?mode=ro',uri=True); print(c.execute('SELECT count(*) FROM messages').fetchone()[0]); c.close()" $database
    if ($LASTEXITCODE -ne 0) { throw '无法读取测试聊天记录' }
    return [int]$count
}
try {
    for ($i = 0; $i -lt 50 -and -not (Test-Path (Join-Path $testDir 'endpoint.txt')); $i++) { Start-Sleep -Milliseconds 100 }
    $endpoint = Get-Content -LiteralPath (Join-Path $testDir 'endpoint.txt') -Raw
    $executable = Join-Path $projectRoot 'src/bin/Release/net10.0-windows/Dafeiyu.exe'
    $app = Start-Process -FilePath $executable -ArgumentList '--ui-test' -WindowStyle Hidden -PassThru
    $desktop = [System.Windows.Automation.AutomationElement]::RootElement
    $chat = Wait-Element $desktop ([System.Windows.Automation.AutomationElement]::NameProperty) '和大肥鱼聊天'
    Set-Text $chat 'chatInput' '坐下'
    Click-Button $chat '发送'
    $null = Wait-Element $chat ([System.Windows.Automation.AutomationElement]::NameProperty) '坐好啦，陪你歇一会儿。'
    $rig = Wait-Element $desktop ([System.Windows.Automation.AutomationElement]::AutomationIdProperty) 'petRig'
    if (-not $rig.Current.Name.Contains('坐下')) { throw '聊天指令没有改变角色姿势' }
    if (Test-Path (Join-Path $testDir 'request.json')) { throw '本地指令不应该请求模型接口' }
    Click-Button $chat '别动'
    'PASS 原生界面：未配置 API 时聊天指令和快捷按钮仍能执行本地动作'
    Click-Button $chat '设置'
    $settings = Wait-Element $desktop ([System.Windows.Automation.AutomationElement]::NameProperty) '大肥鱼 · 设置'
    $petWindow = Get-PetWindow $desktop $app.Id
    $normalWidth = $petWindow.Current.BoundingRectangle.Width
    Select-Tab $settings '使用说明'
    $null = Wait-Element $settings ([System.Windows.Automation.AutomationElement]::NameProperty) '以 DeepSeek 为例'
    'PASS 原生界面：设置内使用说明包含 API 接入步骤'
    Select-Tab $settings '桌宠设置'
    $slider = Wait-Element $settings ([System.Windows.Automation.AutomationElement]::AutomationIdProperty) 'petSize'
    $range = $slider.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern)
    $range.SetValue(50); Start-Sleep -Milliseconds 150
    $smallWidth = $petWindow.Current.BoundingRectangle.Width
    $range.SetValue(200); Start-Sleep -Milliseconds 150
    $largeWidth = $petWindow.Current.BoundingRectangle.Width
    if ($smallWidth -ge $normalWidth -or $largeWidth -le $normalWidth * 1.8) { throw '大小滑块没有实时改变桌宠大小' }
    Click-Button $settings '取消'; Start-Sleep -Milliseconds 150
    if ([Math]::Abs($petWindow.Current.BoundingRectangle.Width - $normalWidth) -gt 2) { throw '取消设置没有恢复桌宠大小' }
    'PASS 原生界面：50%–200% 大小实时预览，取消恢复'
    Click-Button $chat '设置'
    $settings = Wait-Element $desktop ([System.Windows.Automation.AutomationElement]::NameProperty) '大肥鱼 · 设置'
    Set-Text $settings 'apiAddress' $endpoint.Trim()
    Set-Text $settings 'modelName' 'local-ui-fixture'
    $historyBefore = Read-ChatCount (Join-Path $testDir 'chat.db')
    Click-Button $settings '测试连接'
    $null = Wait-Element $settings ([System.Windows.Automation.AutomationElement]::NameProperty) '连接成功，可以保存后聊天。'
    if ((Read-ChatCount (Join-Path $testDir 'chat.db')) -ne $historyBefore) { throw '测试连接不应改变聊天记录' }
    'PASS 原生界面：测试连接成功，不写入聊天历史'
    Select-Tab $settings '桌宠设置'
    $slider = Wait-Element $settings ([System.Windows.Automation.AutomationElement]::AutomationIdProperty) 'petSize'
    $slider.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern).SetValue(125)
    Click-Button $settings '保存设置'
    Set-Text $chat 'chatInput' '你好大肥鱼，今天陪我写代码吧'
    Click-Button $chat '发送'
    $null = Wait-Element $chat ([System.Windows.Automation.AutomationElement]::NameProperty) '锅戴稳啦，我在这里陪你。'
    'PASS 原生界面：打开设置、保存模型、发送消息、显示逐字回复'
    Set-Content -LiteralPath (Join-Path $testDir 'test-complete.signal') -Value 'complete'
    $app.WaitForExit(20000) | Out-Null
    if (-not $app.HasExited -or $app.ExitCode -ne 0) { throw '界面测试未正常退出' }
    Remove-Item -LiteralPath (Join-Path $testDir 'test-complete.signal')
    $restored = Start-Process -FilePath $executable -ArgumentList '--ui-test' -WindowStyle Hidden -PassThru
    $app = $restored
    $chat = Wait-Element $desktop ([System.Windows.Automation.AutomationElement]::NameProperty) '和大肥鱼聊天'
    $null = Wait-Element $chat ([System.Windows.Automation.AutomationElement]::NameProperty) '锅戴稳啦，我在这里陪你。'
    'PASS 原生界面：重启后恢复聊天记录'
    $petWindow = Get-PetWindow $desktop $app.Id
    if ([Math]::Abs($petWindow.Current.BoundingRectangle.Width / $normalWidth - 1.25) -gt .03) { throw '重启后桌宠大小未恢复' }
    'PASS 原生界面：重启后恢复已保存的 125% 大小'
    Set-Content -LiteralPath (Join-Path $testDir 'test-complete.signal') -Value 'complete'
    $app.WaitForExit(20000) | Out-Null
    if (-not $app.HasExited -or $app.ExitCode -ne 0) { throw '重启测试未正常退出' }
    $screenshots = Join-Path $projectRoot 'screenshots'
    New-Item -ItemType Directory -Force -Path $screenshots | Out-Null
    Copy-Item -Path (Join-Path (Split-Path $executable) 'screenshots/*.png') -Destination $screenshots
    @('PASS 未配置 API 时本地指令和动作按钮生效', 'PASS API 使用说明', 'PASS 50%–200% 实时缩放与取消恢复', 'PASS 测试连接不写聊天历史', 'PASS 设置保存、发送与回复显示', 'PASS 重启后聊天记录恢复', 'PASS 重启后大小恢复', 'RESULT 7 passed, 0 failed', "Test data: $testDir") | Set-Content -LiteralPath (Join-Path $screenshots 'ui-test-results.txt') -Encoding utf8
}
finally {
    if ($null -ne $app -and -not $app.HasExited) { Stop-Process -Id $app.Id }
    if (-not $fixture.HasExited) { Stop-Process -Id $fixture.Id }
    Remove-Item Env:DAFEIYU_DATA_DIR -ErrorAction SilentlyContinue
}
