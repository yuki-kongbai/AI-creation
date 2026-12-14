# 大肥鱼：第一版目标与技术选型

日期：2026-12-10。状态：需求由用户逐项确认，技术方案由用户委托选择；已制作 0.1.0 安装试用版，见 validation.md。

## 已确认目标

- Windows 桌宠，交付安装包，名称「大肥鱼」。
- 参考用户提供的蓝发女仆角色图片，保留头顶金属锅，保持原图画风制作二维动画。
- 动作包括待机、眨眼、走动、坐下、拖拽、说话。
- 自由走动，聊天时停下；点击打开聊天框，收起后继续活动。
- 显示层级可在始终置顶和普通显示之间切换。
- 接入 AI 进行文字聊天，在设置中填写 API 地址、密钥和模型名称。
- 保留本地聊天记录，重启后可继续；长期偏好记忆未纳入已确认范围。
- 性格呆萌、可爱；偶尔主动冒气泡，可关闭。
- 托盘支持显示、隐藏、设置、退出。
- 设置中可以切换开机自动启动，默认关闭。
- 第一版不做养成、语音、提醒和软件控制。

## 技术决定

采用 C# + .NET 10 LTS + WPF。只针对 Windows，实现透明无边框宠物窗口，聊天与设置使用独立窗口。

动画采用透明 PNG 序列帧与动作状态机，素材和动作逻辑分离。先校验角色外观和走路循环，再扩充其他动作。用户仅提供了一张静态参考图，其他姿势需要单独制作，不能视为已有完整动画素材。

本地聊天记录使用 SQLite（实现采用 Windows 自带 winsqlite3.dll，避免额外包），设置使用 JSON，API 密钥使用 Windows DPAPI 当前用户范围加密保存。数据放在用户本地应用数据目录，不放安装目录。默认无账号、云同步或自建服务器需求，这是实现假设。

模型请求使用 HttpClient，第一版优先实现 OpenAI 兼容 Chat Completions 接口，支持逐字输出。自定义地址不代表兼容所有厂商的专有协议；具体服务可用性与费用取决于用户选择的供应商。

安装包采用 Inno Setup，应用以自包含方式发布，将所需 .NET 运行时一并打包。交付前检查所用安装器版本的许可条款。目标系统版本与 x64/ARM64 架构在构建前核实。

## 方案比较

| 方案 | 适配情况 | 开发与维护 | 主要取舍 |
|---|---|---|---|
| C# / WPF | 当前只做 Windows，与桌面窗口和系统集成需求匹配 | 单一主要语言，维护本地应用即可 | 跨平台迁移需要重做界面；透明动画窗口性能须实测 |
| Electron / TypeScript | 界面与聊天功能容易扩展 | 维护 Electron 与前端依赖 | 引入 Chromium 多进程架构，常驻桌宠需额外关注资源消耗 |
| Tauri / Rust + 前端 | 适合未来考虑跨平台 | 同时维护 Rust、前端与平台集成 | Windows 依赖 WebView2，对当前项目增加技术面 |

推荐 WPF，决定因素是第一版只做 Windows，桌宠窗口行为是核心需求。三套方案的 AI 服务地区可用性均取决于配置的供应商。用户只需管理自己的 API 地址、模型与密钥；无服务器需要维护。实际占用、安装包体积和动画质量在实现后验证，不预先承诺数字。

## 官方参考

- WPF 透明窗口：https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.allowstransparency?view=windowsdesktop-10.0
- .NET 支持周期：https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
- Windows DPAPI：https://learn.microsoft.com/en-us/dotnet/standard/security/how-to-use-data-protection
- Electron 进程模型：https://www.electronjs.org/docs/latest/tutorial/process-model
- Tauri Windows 安装与 WebView2：https://v2.tauri.app/distribute/windows-installer/
- Inno Setup：https://jrsoftware.org/inno-setup

## 后续顺序

1. 确认角色透明立绘与动作样张。
2. 验证桌宠透明窗口、拖拽、走动和托盘。
3. 接入聊天、历史记录和设置。
4. 补齐动作并完成安装、运行与卸载验证。

以上是制作顺序，最终交付范围仍为全部已确认目标。当前无会改变推荐方案的待定问题。
