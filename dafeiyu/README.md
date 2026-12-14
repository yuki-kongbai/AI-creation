# 大肥鱼 · Windows AI 桌宠

一个蓝发女仆形象的 Windows 桌宠，支持 AI 文字聊天、可摘下的盆、触摸互动与侧面行走。当前版本 **1.0.1**。

![桌宠形象](assets/fix-sit-blink/pet-preview.png)

## 功能

- 平时只显示桌宠；单击随机冒出一句台词，双击打开聊天。
- 接入 OpenAI 兼容接口，支持自定义 API 地址、密钥和模型名称；内置 DeepSeek 填写示例与连接测试。
- 保留本地聊天记录，密钥通过 Windows 当前用户加密保存。
- 拖动盆可以摘下、落地回弹，拖回头顶自动戴好。
- 摸头、戳脸、提起和落地反馈；坐下使用完整姿态分帧，眨眼使用独立表情帧。
- 支持“过来、坐下、站起来、别动、自由活动、戴好盆”等本地指令。
- 50%–200% 大小调节、置顶切换、托盘控制和开机启动设置。

![坐下、起身与眨眼预览](screenshots/sit-blink-fix/sit-blink-fixed.gif)

## 使用

安装后右键桌宠打开设置。填入自己的 API 地址、密钥和模型名称，先“测试连接”，再“保存设置”。“使用说明”页有完整操作步骤与错误排查。

关闭聊天窗口会收起聊天；彻底退出请使用托盘菜单。“设置 → 桌宠设置”可调节大小。

[聊天界面](screenshots/final/chat.png) · [内置说明](screenshots/final/manual.png) · [大小设置](screenshots/final/desktop-settings.png)

## 从源码构建

环境：Windows x64、.NET 10 SDK。图像检查需要 Python 及 Pillow；构建安装包还需要 Inno Setup。

在本目录运行 PowerShell：

```powershell
python -m pip install -r requirements-dev.txt
./tools/build.ps1
```

也可以直接编译：

```powershell
dotnet build ./src/Dafeiyu.csproj -c Release
```

生成安装包：

```powershell
./tools/build.ps1 -Package
```

脚本优先使用 `tools/dotnet` 和 `tools/inno` 中的本地工具，也支持系统安装的 SDK 与 Inno Setup。所需运行素材已包含；SDK、工具缓存和安装产物不提交到 Git。

## 验证与实现

- C# / WPF / .NET 10，SQLite 本地记录，Windows DPAPI 密钥加密。
- `tools/build.ps1`：构建及行为测试。
- `tools/check-artwork.py`：真实渲染的坐姿、闭眼及历史错误反例检查；打包前强制执行。
- `tools/ui-test.ps1`：聊天、API 设置、说明、缩放与重启恢复。需要可交互的 Windows 桌面。
- `Dafeiyu.exe --interaction-test`：真实鼠标交互检查，会短暂移动鼠标。
- `tools/upgrade-test.ps1`：升级回归，需要准备对应历史版本的发布目录。

[1.0.1 修复与验证记录](docs/validation-1.0.1.md) · [视觉约定](DESIGN.md) · [坐姿/表情素材记录](assets/fix-sit-blink/GENERATION.md)

角色使用二维图像分帧和分层合成。运行用图集已包含，原始参考照片未随源码上传。移动范围目前按主显示器工作区处理。

聊天记录及本机设置位于 `%LOCALAPPDATA%\Dafeiyu`，不包含在仓库中。对话预览采用本地测试接口的示例内容。
