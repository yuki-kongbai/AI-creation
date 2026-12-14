# 大肥鱼 0.2.0 验证记录

日期：2026-12-10，Windows x64。本次新增需求见 decisions-v2.md。

## 交付

- 安装包：dist/Dafeiyu-Setup-0.2.0-x64.exe。
- 大小：67,462,164 字节，约 64.3 MiB。
- SHA256：73B51377A4871C9C8CCF6A67BD7D054CEC21ADC8D4F49437D77433C04119E370。
- 保留第一版安装包；正式升级使用同一个 AppId 和用户数据目录。
- 角色素材：assets/v2/rig-green.png；程序内实际渲染的预览：assets/v2/pet-preview.png。最终生成提示词见 assets/v2/GENERATION.md。

## 实现结果

- 使用二维分层关节与弹簧阻尼连续驱动；头发、头、手臂、短腿与盆分开控制，包含轻呼吸、眨眼、步态、延迟晃动和有限形变。
- 盆可单独拖下，身体原地不动；松手下落回弹；拖回头顶吸附；右键与托盘可找回。
- 摘盆后按住头顶移动触发摸头；戳脸和碰身体产生回弹；拖动身体提起，松手落地。
- 聊天输入、快捷按钮和右键支持六种指令，无 API 时也可执行本地动作。
- 保留原聊天接口、模型设置、记录、托盘、显示层级和开机启动设置。

## 已通过的检查

1. ./tools/build.ps1 -Package：编译成功，0 警告、0 错误；11 项行为测试通过，0 失败。覆盖原 6 项聊天/存储行为，以及指令边界、过来到达/停止、坐下站起、盆物理回弹、弹性收敛。
2. Dafeiyu.exe --interaction-test：14 项真实鼠标与原生菜单检查通过，0 失败。实际操作摘盆、头部触摸、脸颊点击、身体点击、提起、释放、戴回、菜单坐下/站起/找盆和连续行走。使用能够访问 Windows 交互桌面的进程运行，结束后恢复鼠标位置。
3. ./tools/ui-test.ps1：3 项 Windows UI Automation 流程通过，0 失败。无 API 的本地指令与按钮、设置保存/发送/流式显示、重启恢复聊天。
4. ./tools/upgrade-test.ps1：7 项安装检查通过，0 失败。先安装 0.1.0 再原位升级 0.2.0，两个版本均独立启动；API 地址、模型名称、加密密钥和聊天数据库保留；升级后正常卸载，程序移除，用户数据保留。测试编译使用隔离 AppId，不改变正式版安装登记。

## 可复查证据

- screenshots/ui-test-results.txt。
- screenshots/upgrade-test-results.txt。
- screenshots/v2-interactions/results.txt。
- screenshots/v2-interactions/01-standing.png、02-no-hat.png、04-head-pat.png、06-lifted.png、09-sitting.png、10-walking.png。
- screenshots/chat.png、settings.png、pet.png、no-hat.png。

截图已检查：完整头顶、短腿比例、手臂与裙摆拼接、坐姿、拖起与行走姿态、聊天指令按钮。原生 WPF 窗口使用 Windows UI Automation 和 Win32 鼠标验证。

## 使用与限制

- 升级前从托盘退出旧版，再运行安装包。
- 单击角色改为触摸；双击、旁边“聊天”按钮和右键仍可打开聊天。
- “过来”沿桌面底边走向鼠标所在的横向位置；移动范围按主显示器工作区约束。未验证多显示器混合缩放及其他电脑。
- 角色是自定义二维分层骨架，并非三维模型或 Live2D 网格模型。
- 原模型聊天代码未改动；本次 HTTP 测试使用本机接口，不声称重新验证了用户真实 DeepSeek 账号。
- 开机启动注册逻辑沿用第一版，尚未进行真实注销/开机测试；自动化测试使用隔离的启动项路径。
