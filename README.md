<p align="center"><strong>English</strong> · <a href="./README.zh-CN.md">简体中文</a></p>

<p align="center">
  <img src="./.github/logo.png" width="96" height="96" alt="OutlookTray icon">
</p>

<h1 align="center">OutlookTray</h1>

<p align="center">
  Close the new Outlook window and keep mail running in the system tray.<br>
  Double-click the Outlook icon to bring it back.
</p>

<p align="center">
  <a href="https://github.com/nkguo/outlooktray/releases"><strong>Download OutlookTray</strong></a>
  · <a href="#installation">Installation</a>
  · <a href="https://github.com/nkguo/outlooktray/issues">Report an issue</a>
  · <a href="./LICENSE">MIT license</a>
</p>

---

OutlookTray is a lightweight utility for **new Outlook for Windows**. It can hide the main window when you close or minimize it, even when Outlook’s own **Hide when minimized** option is off. Reading and compose windows keep their usual behavior, including draft prompts.

OutlookTray leaves your Outlook configuration, accounts, mail rules and notification settings untouched. It does not log email content.

## Windows and tray icons

| To | Do this |
| --- | --- |
| Hide Outlook | Click **×** or **Minimize** on the main window. You can configure these actions separately. |
| Restore your inbox | Double-click **Outlook’s own icon** in the system tray. Expand **∧** if the icon is hidden. |
| Open settings | Double-click **OutlookTray**, right-click it and choose **Settings**, or run the EXE again. |
| Keep only Outlook’s icon | Right-click OutlookTray and choose **Hide tray icon**. To bring it back, reopen settings and clear **Hide the OutlookTray icon**. |
| Quit the utility | Click **Exit** in settings and confirm, or choose **Exit OutlookTray** from the tray menu to quit immediately. Outlook stays open. |

**Language** &nbsp; Setup and the app initially follow the Windows display language. Chinese locales use Simplified Chinese. Other locales use English. In **General → Language**, select **System default**, **简体中文** or **English**. Your choice takes effect immediately and persists across launches. GitHub release notes stay in their original language.

**Settings apply immediately.** Closing settings leaves OutlookTray running. **Reset** asks for confirmation, restores the system language and automatic download source, disables sign-in startup, shows the tray icon, and restores both window actions. If you enable startup again, Outlook launches after a five-second delay by default.

### Start Outlook in the tray

Enable **Start at sign-in** and **Start Outlook in the tray at sign-in**. OutlookTray starts immediately at your next Windows sign-in and waits **5 seconds** before launching Outlook. You can set the delay to 0–120 seconds.

If Outlook is already running or you open it during the delay, OutlookTray skips the automatic launch and leaves the window alone. If you quit Outlook, it stays closed until you open it again.

> [!TIP]
> To send **×** to the tray but keep **Minimize** on the taskbar, enable **Minimize to tray on close**. Turn off both **Hide in tray when minimized** in OutlookTray and **Hide when minimized** in Outlook.

## Installation

Install **new Outlook** and sign in first. Classic Outlook is unsupported. You need a desktop edition of Windows 10 version 1809 (build 17763) or later on x64. Windows 11 is recommended.

### Choose a download

Open [GitHub Releases](https://github.com/nkguo/outlooktray/releases) and select one file under **Assets**.

| Edition | File ending | How to use it |
| --- | --- | --- |
| **Installer (recommended)** | `-Setup-x64.exe` | Run the wizard, then open **OutlookTray Settings** from Start. |
| **Portable** | [`OutlookTray.exe`](https://github.com/nkguo/outlooktray/releases/latest/download/OutlookTray.exe) | Save the single EXE in a permanent folder and double-click it. |

Both editions require **.NET 10 Desktop Runtime x64**. Setup checks for it, downloads it from Microsoft if needed and verifies its SHA-256 hash. Windows may ask for administrator permission to install the runtime. For the portable edition, first install **.NET Desktop Runtime → Windows x64** from [Microsoft’s .NET 10 download page](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

### Check for updates

The version appears below the app name. About 30 seconds after startup, OutlookTray checks for a stable release. Click **Check for updates** to check sooner and skip that automatic check. The button changes to **Update available** when a newer version is found. When launched at sign-in, OutlookTray also sends a Windows notification. Clicking it opens settings.

Select **Update available** to see release notes, version and size. **Later** keeps the reminder. **Update and restart** updates either edition in place. Only OutlookTray restarts.

Downloads start with GitHub and fall back to gh-proxy.com, ghfast.top and ghproxy.net in that order. You can also pick a source manually. Version details and SHA-256 hashes come only from GitHub’s API or the release’s `update.json`. If neither is available, try again later. Files that fail verification never run.

### First run

1. Open OutlookTray and check **Minimize to tray on close**.
2. Wait for the Outlook inbox to load, then click **×** on the main window.
3. Check that the taskbar window disappears. Double-click the Outlook tray icon to restore it.

<details>
<summary>Troubleshooting and compatibility</summary>

Outlook handles `Alt+F4` normally. Its window may briefly appear at sign-in. Window layouts can vary between Outlook versions. Use `--check` below to test detection.

| Symptom | What to check |
| --- | --- |
| The window stays on the taskbar after clicking **×** | Make sure OutlookTray is running, restore Outlook and wait for the inbox to finish loading. |
| Minimize works but **×** closes the window | Check Task Manager for OutlookTray and run the window check below. |
| Outlook does not launch at sign-in | Check for a background `olk.exe` process and verify the `%LOCALAPPDATA%\Microsoft\WindowsApps\olk.exe` alias. |
| Outlook appears at sign-in | Check other startup entries. OutlookTray skips an existing Outlook process. |
| Messages moved by rules produce no alerts | Hiding the window doesn't change Outlook's mail notification behavior. |

</details>

<details>
<summary>Upgrades, moving the app and uninstalling</summary>

Run a newer installer to upgrade. Before moving or renaming the portable EXE, disable sign-in startup. Run the EXE from its new location and enable startup again. Both editions share your preferences.

Uninstalling from Windows **Installed apps** removes the startup entry and shortcut, keeping your preferences.

- Settings file: `%LOCALAPPDATA%\OutlookTray\settings.json`
- Startup entry: `OutlookTray` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, containing the executable path and `--startup`.

</details>

<details>
<summary>Command line and window detection</summary>

| Argument | Behavior |
| --- | --- |
| None or `--settings` | Open settings in the current instance or start one. |
| `--background` | Start monitoring without opening settings. |
| `--stop` | Exit without changing startup preferences. |
| `--enable` | Enable sign-in startup and start the utility if needed. |
| `--startup` | Run the sign-in sequence, including the optional delayed Outlook launch. |
| `--disable` | Remove the startup entry and quit. |
| `--check` | Test window and title bar detection without changing settings or starting a background instance. |

Only one instance runs per Windows session, even across editions and renamed EXEs. Running `--startup` again does not restart the countdown.

### Test window detection

Open the inbox and leave all three title bar buttons unobstructed. After building from source, run these commands from the repository root.

```powershell
dotnet .\src\OutlookTray\bin\Release\net10.0-windows\OutlookTray.dll --check
$LASTEXITCODE
```

| Exit code | Meaning |
| --- | --- |
| `0` | The main window was detected and only the close button matched. |
| `1` | An error occurred. Check the message. |
| `2` | No visible Outlook inbox window was detected. |
| `3` | The title bar button area could not be read. |
| `4` | The hit test failed. Check for overlapping windows or a changed layout. |

The check never clicks a button. Test closing, restoring and closing separate mail windows manually.

</details>

<details>
<summary>Build and release</summary>

On Windows, install the .NET 10 SDK and run this command in PowerShell from the repository root.

```powershell
dotnet build .\OutlookTray.slnx -c Release
```

To build both editions, install Inno Setup 6.7 and run `.\build\Build-Setup.ps1 -Version 1.0.0` in PowerShell 7. Use `-Compiler` to specify ISCC.exe. The portable EXE, installer and checksums are in `src\OutlookTray\bin\Release\net10.0-windows\win-x64\publish`. When updating the runtime dependency, update both the Microsoft URL and SHA-256 hash in `installer\OutlookTray.iss`.

Run **Build and release** manually for test artifacts. Pushing a tag such as `v1.0.0` builds both editions and verifies them against the generated checksums. Releases include `OutlookTray.exe`, the versioned installer and `update.json` with SHA-256 hashes. Only the publish job has write access to repository contents.

</details>
