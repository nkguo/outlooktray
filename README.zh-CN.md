<p align="center"><a href="./README.md">English</a> · <strong>简体中文</strong></p>

<p align="center">
  <img src="./.github/logo.png" width="96" height="96" alt="OutlookTray 图标">
</p>

<h1 align="center">OutlookTray</h1>

<p align="center">
  关掉新版 Outlook 的主窗口，让它留在系统托盘。<br>
  需要看邮件时，双击 Outlook 图标即可回来。
</p>

<p align="center">
  <a href="https://github.com/nkguo/outlooktray/releases"><strong>下载 OutlookTray</strong></a>
  · <a href="#安装与首次使用">安装指南</a>
  · <a href="https://github.com/nkguo/outlooktray/issues">反馈问题</a>
  · <a href="./LICENSE">MIT 许可</a>
</p>

---

OutlookTray 是一款适用于 Windows **新版 Outlook** 的轻量工具。点击主窗口的 **×** 或 **最小化** 即可将 Outlook 收到系统托盘，保持后台运行。无需勾选 Outlook 自带的「最小化时隐藏」。

OutlookTray 不读写 Outlook 配置，不修改账户、邮件规则或通知设置，也不记录邮件内容。

## 窗口与托盘

| 想做什么 | 怎么操作 |
| --- | --- |
| 收起 Outlook | 点击主窗口的 **×** 或 **最小化**。两种行为可在设置中分别开关。 |
| 恢复邮件主窗口 | 双击系统托盘中的 **Outlook** 原生图标。找不到时，先展开任务栏右侧的 **∧**。 |
| 打开工具设置 | 双击 **OutlookTray** 图标，或右键选择 **设置**。再次运行程序也能打开同一个设置窗口。 |
| 只保留 Outlook 图标 | 右键点击 OutlookTray，选择 **隐藏托盘图标**。要恢复图标，重新打开设置并取消勾选隐藏选项。 |
| 退出工具 | 在设置中点击 **退出工具** 并确认，或从托盘菜单直接退出。Outlook 会继续运行。 |

**语言选择**　安装程序和工具首次启动时会跟随 Windows 显示语言。中文系统使用简体中文，其他系统使用英文。在 **常规 → 语言** 中可选择 **跟随系统**、**简体中文** 或 **English**，切换后立即生效并记住选择。GitHub 发布说明保留原文。

**设置即时生效。** 勾选或取消勾选复选框后无需额外操作。关闭设置窗口后，工具仍在后台运行。

点击 **重置** 并确认后，语言会恢复为跟随系统，工具会关闭自启动、显示托盘图标，并恢复关闭和最小化时收起 Outlook 的功能。下载来源恢复为自动。重新开启自启动后，默认会延迟 5 秒启动 Outlook 并收起到托盘。

### 登录后自动收起 Outlook

勾选 **开启自启动**，再勾选 **开机启动并最小化到托盘**。下次登录 Windows 时，OutlookTray 会立即运行，默认等待 **5 秒** 再启动 Outlook。延迟可设为 0–120 秒。

如果等待期间手动打开了 Outlook，或已有 Outlook 后台进程，工具会跳过这次自动启动和隐藏。主动退出 Outlook 后，工具不会反复拉起它。稍后手动打开时，主窗口会正常显示。

> [!TIP]
> 想让 **×** 收到托盘、**最小化** 留在任务栏？保留「关闭时最小化到托盘」，同时关闭工具的「最小化时托盘显示」和 Outlook 自带的「最小化时隐藏」。

## 安装与首次使用

请先安装并登录**新版 Outlook**。经典版 Outlook 不适用。需要 x64 桌面版 Windows 10 1809（内部版本 17763）或更高版本，推荐 Windows 11。

### 选择下载版本

在 [GitHub Releases](https://github.com/nkguo/outlooktray/releases) 的 **Assets** 中，按文件名末尾选择一个版本即可。

| 版本 | 文件名结尾 | 如何使用 |
| --- | --- | --- |
| **安装版（推荐）** | `-Setup-x64.exe` | 运行安装向导。安装完成后，从开始菜单打开 **OutlookTray 设置**。 |
| **单文件绿色版** | [`OutlookTray.exe`](https://github.com/nkguo/outlooktray/releases/latest/download/OutlookTray.exe) | 将 EXE 放到固定目录，双击运行。无需安装 OutlookTray。 |

两个版本都需要 **.NET 10 Desktop Runtime x64**。安装版会自动检测，缺少时从微软在线下载并校验 SHA-256，安装运行时可能需要管理员权限。绿色版用户请先安装 [微软 .NET 10 下载页](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0) 中的 **.NET Desktop Runtime → Windows x64**。

### 检查与安装更新

标题下方显示当前版本。OutlookTray 就绪约 30 秒后会在后台检查最新正式版。提前手动检查会取消本次自动检查。登录自启动时若发现新版本，Windows 会发送通知，点击可打开设置页。发现更新后，左下角会显示 **有新版本** 和下载图标。也可以点击 **检查新版本** 手动检查。

打开更新详情可查看发布说明、版本和文件大小。选择 **稍后** 会保留提醒。点击 **更新并重启** 后，两个版本都会在原目录升级。重启的只有 OutlookTray，Outlook 会继续运行。

默认先从 GitHub 下载，失败后依次尝试第三方加速服务 gh-proxy.com、ghfast.top 和 ghproxy.net。也可以在详情中指定直连或某个镜像。版本信息和 SHA-256 校验值仅从 GitHub 官方接口或发布页的 `update.json` 读取。两者都不可用时，请稍后重试。校验不通过的文件不会执行。

### 第一次使用

1. 打开 OutlookTray，确认「关闭时最小化到托盘」已勾选。
2. 等新版 Outlook 的邮件主页加载完成，点击主窗口右上角的 **×**。
3. 确认任务栏上的窗口已收起，再双击托盘中的 **Outlook** 图标恢复窗口。

<details>
<summary>常见问题与兼容性</summary>

`Alt+F4` 仍由 Outlook 处理。登录时自动启动 Outlook 可能短暂显示窗口。不同版本的 Outlook 窗口布局可能有差异，可使用下方的 `--check` 检查主窗口识别情况。

| 现象 | 建议 |
| --- | --- |
| 点击 **×** 后仍有任务栏窗口 | 确认工具仍在运行，恢复主窗口并等待邮件主页加载完成后重试 |
| **—** 能隐藏，**×** 却关闭了窗口 | 确认任务管理器中有 OutlookTray，等待邮件主页加载完成，再运行下方的窗口检查 |
| 登录后 Outlook 没有自动打开 | 检查是否已有后台 `olk.exe`，以及 `%LOCALAPPDATA%\Microsoft\WindowsApps\olk.exe` 启动别名是否可用 |
| 登录后 Outlook 自行弹出 | 检查是否还配置了其他 Outlook 自启入口。工具会跳过已运行的 Outlook |
| 规则移到其他文件夹的邮件没有通知 | 托盘驻留不会改变 Outlook 的邮件通知机制 |

</details>

<details>
<summary>升级、移动、卸载与配置位置</summary>

安装版可直接覆盖升级。移动或重命名绿色版前，请先关闭自启动，再从新位置运行并重新启用。两个版本共用当前用户的配置。

从 Windows 的「已安装的应用」卸载时，会移除本程序的自启动项和快捷方式，保留个人偏好。

- 配置文件为 `%LOCALAPPDATA%\OutlookTray\settings.json`。
- 登录启动项位于 `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`，值名为 `OutlookTray`，内容是程序完整路径及 `--startup` 参数。

</details>

<details>
<summary>命令行参数与窗口检查</summary>

| 参数 | 行为 |
| --- | --- |
| 无参数或 `--settings` | 打开设置，后台已运行时唤出同一实例 |
| `--background` | 仅启动后台监测 |
| `--stop` | 退出后台实例，保留自启设置 |
| `--enable` | 注册登录自启，并在工具尚未运行时启动它 |
| `--startup` | 登录时使用，额外执行一次延迟启动流程 |
| `--disable` | 移除登录启动项并通知常驻实例退出 |
| `--check` | 仅检查窗口识别和标题栏按钮，不启动常驻实例，不修改设置 |

同一 Windows 会话只保留一个常驻实例。安装版、绿色版和改名后的 EXE 共用固定的实例标识。再次双击会唤起已运行实例的设置窗口，再运行 `--startup` 不会重新触发倒计时。

### 检查主窗口识别

打开新版 Outlook 的邮件主页，确保标题栏三个按钮均可见且未被遮挡。从源码构建后，在项目根目录运行以下命令，查看退出码。

```powershell
dotnet .\src\OutlookTray\bin\Release\net10.0-windows\OutlookTray.dll --check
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

</details>

<details>
<summary>从源码构建与发布</summary>

在 Windows 上安装支持 .NET 10 的 SDK，在项目根目录打开 PowerShell 并运行以下命令。

```powershell
dotnet build .\OutlookTray.slnx -c Release
```

### 安装包与自动发布

本地安装 Inno Setup 6.7 后，在 PowerShell 7 执行 `.\build\Build-Setup.ps1 -Version 1.0.0`。可用 `-Compiler` 指定 ISCC.exe。绿色版、安装包和校验文件均位于 `src\OutlookTray\bin\Release\net10.0-windows\win-x64\publish`。更新运行时依赖时须同步修改 `installer\OutlookTray.iss` 中的微软安装器地址与 SHA-256。

GitHub Actions 的 **Build and release** 可手动运行以生成测试产物。推送形如 `v1.0.0` 的标签后，工作流会构建绿色版和安装版，并用构建时生成的 `.sha256` 文件校验两个 EXE。发布附件包括 `OutlookTray.exe`、带版本号的安装包和包含 SHA-256 校验值的 `update.json`。只有发布任务获得仓库内容写权限。

</details>
