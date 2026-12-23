# OutlookTray

让 Windows 11 上的新版 Outlook 在点击主窗口 **×** 时最小化到系统托盘。双击 Outlook 原有的托盘图标即可恢复窗口。

仅适用于新版 Outlook，不支持经典版 Outlook。

## 快速开始

1. 确认新版 Outlook 已完成首次登录。如果要让工具自动开启「最小化时隐藏」，请先正常退出 Outlook。
2. 确认已安装 **.NET 10 桌面运行时**。如果项目中还没有 `bin\Release\net10.0-windows\OutlookTray.exe`，请先按下文的「从源码构建」生成程序。
3. 双击 [Enable.cmd](Enable.cmd)。工具立即在后台运行，并为当前用户注册登录自启。
4. **首次启用后，请手动打开 Outlook**，等邮件主页加载完成，再点击右上角 **×**。窗口应从任务栏隐藏，双击通知区域中的 Outlook 图标即可恢复。图标可能收在 **∧** 菜单中。

如果 Outlook 已经在运行，工具会跳过配置写入。此时可以右键单击 Outlook 托盘图标，手动勾选「最小化时隐藏」。

## 日常使用

| 操作 | 结果 |
| --- | --- |
| 左键单击主窗口 **×** | 工具向 Outlook 发送原生最小化命令 |
| 点击主窗口 **—** | 沿用 Outlook 自己的最小化行为 |
| 关闭独立阅读窗口或写邮件窗口 | 由 Outlook 正常处理，包括未保存草稿提示 |
| 按 `Alt+F4` | 由 Outlook 正常处理关闭请求 |
| 退出后重新打开 Outlook | 工具重新识别主窗口，手动打开的窗口保持显示 |

**登录时的 5 秒延迟只适用于 Outlook。** OutlookTray 启动后立即开始识别窗口，另一个线程等待约 5 秒。等待期间每隔约 250 毫秒检查一次。只要检测到当前会话已有 `olk.exe`，包括后台进程，就取消本次自动启动和隐藏。

如果等待结束时仍未检测到 Outlook，工具会请求以最小化方式启动它，并在约 30 秒内尝试识别本次启动的邮件主页。必要时会短暂还原再最小化，因此窗口可能闪现。工具不会在用户退出 Outlook 后反复拉起它。

## 停用、移动或升级

双击 [Disable.cmd](Disable.cmd) 停止 OutlookTray 并删除当前用户的登录启动项。Outlook 会继续运行，**「最小化时隐藏」不会自动恢复到启用工具前的状态**。如需取消，请在停用工具后右键单击 Outlook 托盘图标，取消勾选该项。

移动项目或重新构建前先停用工具，避免旧路径失效或可执行文件被占用。完成后在新目录双击 `Enable.cmd` 重新启用。

## 工具会修改哪些设置

### Windows 登录启动项

`Enable.cmd` 在以下注册表位置写入名为 `OutlookTray` 的值，内容为当前可执行文件的完整路径和 `--startup` 参数。

```text
HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run
```

### Outlook 的「最小化时隐藏」

每次新启动一个常驻的 OutlookTray 实例时，工具会在当前会话未运行 Outlook 的情况下检查以下文件。

```text
%LOCALAPPDATA%\Microsoft\Olk\UserSettings.json
```

| 顶层 `HideOnMinimize` 的状态 | 处理方式 |
| --- | --- |
| 字符串 `"false"` 或布尔值 `false` | 改为同类型的 `"true"` 或 `true` |
| 有效的非空 JSON 对象缺少此字段 | 追加 `"HideOnMinimize": "true"` |
| 已开启、字段重复或值无法识别 | 不写入 |

工具只替换目标值或插入新字段，保留其他原始字节。写入前会重新比对文件内容并检查 Outlook 进程。文件不存在、为空、只读、超过 4 MiB、属于重解析点或无法按 UTF-8 JSON 解析时，工具会跳过修改。

这是新版 Outlook 的内部设置，更新后可能发生变化。工具不修改邮件规则、通知选项或账户设置，也不记录鼠标点击或邮件内容。

## 常见问题

| 现象 | 建议 |
| --- | --- |
| 点击 **×** 后仍有任务栏窗口 | 先点击 **—** 测试原生最小化。如果也没有隐藏，检查 Outlook 托盘菜单中的「最小化时隐藏」 |
| **—** 能隐藏，**×** 却关闭了窗口 | 确认任务管理器中有 OutlookTray，等待邮件主页加载完成，再运行下方的窗口检查 |
| 登录后 Outlook 没有自动打开 | 检查是否已有后台 `olk.exe`，以及 `%LOCALAPPDATA%\Microsoft\WindowsApps\olk.exe` 启动别名是否可用 |
| 登录后 Outlook 自行弹出 | 检查是否还配置了其他 Outlook 自启入口。工具会跳过已运行的 Outlook |
| 规则移到其他文件夹的邮件没有通知 | 托盘驻留不会改变 Outlook 的邮件通知机制 |

## 从源码构建

在 Windows 上安装支持 .NET 10 的 SDK，在项目根目录打开 PowerShell 并运行以下命令。

```powershell
dotnet build .\OutlookTray.csproj -c Release
```

两个启停脚本都使用 `bin\Release\net10.0-windows\OutlookTray.exe`。请保留同目录的运行文件。

### 命令行参数

| 参数 | 行为 |
| --- | --- |
| 无参数 | 运行工具并检查托盘偏好，不注册自启，也不启动 Outlook |
| `--enable` | 注册登录自启，并在工具尚未运行时启动它 |
| `--startup` | 登录时使用，额外执行一次延迟启动流程 |
| `--disable` | 移除登录启动项并通知常驻实例退出 |
| `--check` | 仅检查窗口识别和标题栏按钮，不启动常驻实例，不修改设置 |

同一 Windows 会话只保留一个常驻实例。已有实例时，再运行 `--startup` 不会重新触发倒计时。

### 检查主窗口识别

打开新版 Outlook 的邮件主页，确保标题栏三个按钮均可见且未被遮挡。在项目根目录运行以下命令，查看退出码。

```powershell
dotnet .\bin\Release\net10.0-windows\OutlookTray.dll --check
$LASTEXITCODE
```

| 退出码 | 含义 |
| --- | --- |
| `0` | 已识别主窗口，三个按钮中只有关闭按钮命中拦截条件 |
| `1` | 程序出现异常，请查看错误提示 |
| `2` | 未识别可见的 Outlook 邮件主窗口 |
| `3` | 无法读取标题栏按钮区域 |
| `4` | 按钮命中结果不符，可能被遮挡或界面布局已改变 |

检查不会实际点击按钮。要验证完整行为，请分别测试主窗口关闭、托盘恢复和独立邮件窗口关闭。
