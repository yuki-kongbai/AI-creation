# 大肥鱼 1.0 最终交付验证

日期：2026-12-11。平台：本机 Windows x64。

## 安装包

- 文件：dist/Dafeiyu-Setup-1.0.0-x64.exe。
- 大小：68,642,310 字节，约 65.5 MiB。
- SHA256：C761872008834F79A8FC1B8139DAD5FCEF8B33E7BBB6D70894D62B86AC5B5469。
- 包含运行时。正式版沿用原 AppId 和数据目录，保留旧安装包。

## 本次完成

- 正常启动只显示透明桌宠，无常驻按钮、聊天窗口或启动气泡。
- 单击使用用户明确确认的 8 句随机台词，5 秒后消失；双击打开聊天，抑制单击气泡。
- 集成已确认的正面形象、真实侧面行走与贴合盆，保留鱼鳍耳、发箍、呆毛和鱼尾。白底处理保留围裙和花边的白色材质。
- 聊天界面改为浅蓝底、蓝色发送气泡、白色回复、圆角输入框，保留流式回复、停止、历史、指令与收起。
- 设置增加模型连接测试、DeepSeek 示例和使用说明，介绍 API 地址/密钥/模型填写以及错误排查。
- 桌宠大小 50%–200% 实时预览；盆同比例缩放、气泡字号不变；取消恢复、保存后重启保留。

## 验证结果：45 项通过，0 失败

| 检查 | 结果 | 覆盖 |
|---|---|---|
| ./tools/build.ps1 -Package | 12 项行为通过；0 警告、0 编译错误 | SQLite 持久化、加密、API 地址与真实本机 HTTP 流式/非流式解析、取消、指令边界、动作/回弹、白色材质保留；设置测试含大小持久化 |
| 最终自包含程序 --interaction-test | 19 项通过 | 静默桌面、单击确认台词、气泡消失、双击聊天、收起、摘盆身体原位、盆落地、摸头、戳脸、碰身体、拖起/落地、吸附戴回、菜单指令及连续侧面行走 |
| ./tools/ui-test.ps1 | 7 项通过 | 无 API 本地指令、内置说明、50%/200% 实时缩放与取消恢复、测试连接不写历史、保存并聊天、重启记录恢复、重启 125% 大小恢复 |
| ./tools/upgrade-test.ps1 | 7 项通过 | 0.2.0 安装/独立启动、1.0.0 原位升级/独立启动、模型地址/名称/加密密钥/聊天库保留、正常卸载、程序移除且数据保留 |

真实鼠标测试在可访问 Windows 交互桌面的进程运行，操作本项目窗口并恢复鼠标位置；最终自包含程序在没有 DOTNET_ROOT 的环境运行。升级安装使用隔离测试 AppId，避免改动正式安装登记。测试启动项也使用独立路径。

## 截图与结果文件

- screenshots/final/chat.png：蓝色聊天界面。
- screenshots/final/settings.png：模型连接设置。
- screenshots/final/manual.png：内置使用说明。
- screenshots/final/desktop-settings.png：大小滑块。
- screenshots/final/before/chat.png：第二版聊天界面对照。
- screenshots/final/interactions/00-quiet-desktop.png：平时只有桌宠。
- screenshots/final/interactions/00-click-bubble.png：单击气泡。
- screenshots/final/interactions/results.txt：最终自包含程序真实鼠标结果。
- screenshots/final/ui-test-results.txt：界面流程结果。
- screenshots/final-upgrade-test-results.txt：升级结果。

界面按 de-slop 清单检查：保留用户要求的蓝色色调，使用纯色；无渐变、发光、装饰卡片或 emoji；聊天、设置、说明和缩放操作文字未见截断或重叠。WPF 使用 Windows UI Automation 与原生鼠标验证。

## 实际边界

- API 回归使用本机测试接口，没有使用用户真实密钥重新调用 DeepSeek。官方接入示例和错误码参考已列入使用说明。
- 当前移动范围为主显示器工作区；未覆盖其他电脑、多显示器混合缩放。
- 开机启动设置采用当前用户启动项，未执行真实注销/重启的开机测试。
- 二维分层与图像合成实现，不是三维模型或 Live2D SDK。用户提供与确认的素材记录见 assets/revision-preview。

## 使用

从托盘退出旧版后运行安装包。右键桌宠 → 设置 → 桌宠设置可调节大小；“使用说明”介绍操作和 API 接入。正常启动不会自动打开任何设置或聊天窗口。
