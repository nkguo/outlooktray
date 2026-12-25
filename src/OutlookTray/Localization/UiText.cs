using System.Collections.Generic;
using System.Globalization;
using System.Windows;

namespace OutlookTray.Localization;

internal static class UiText
{
    private static readonly bool SystemChinese = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";
    private static bool chinese = SystemChinese;

    internal static void Select(string language) =>
        chinese = language switch { "zh" => true, "en" => false, _ => SystemChinese };

    internal static string Get(string key) => chinese ? Strings[key].Chinese : Strings[key].English;

    internal static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.GetCultureInfo(chinese ? "zh-CN" : "en-US"), Get(key), args);

    internal static void Apply(ResourceDictionary resources)
    {
        foreach (var key in Strings.Keys) resources["UI." + key] = Get(key);
    }

    private static readonly Dictionary<string, (string English, string Chinese)> Strings = new()
    {
        ["WindowTitle"] = ("OutlookTray Settings", "OutlookTray 设置"),
        ["Project"] = ("View OutlookTray on GitHub", "在 GitHub 上查看 OutlookTray"),
        ["General"] = ("General", "常规"),
        ["Language"] = ("Language", "语言"),
        ["System"] = ("System default", "跟随系统"),
        ["Startup"] = ("Start at sign-in", "开启自启动"),
        ["Hide"] = ("Hide the OutlookTray icon", "隐藏 OutlookTray 托盘图标"),
        ["HideHelp"] = ("Reopen settings from Start or run the EXE again.", "隐藏后，可从开始菜单或再次运行 EXE 打开设置。"),
        ["Behavior"] = ("Outlook startup and window behavior", "Outlook 启动与窗口行为接管"),
        ["Launch"] = ("Start Outlook in the tray at sign-in", "开机启动并最小化到托盘"),
        ["Delay"] = ("Delay", "延迟"),
        ["DelayName"] = ("Startup delay in seconds", "启动延迟秒数"),
        ["Increase"] = ("Add one second", "增加一秒"),
        ["Decrease"] = ("Subtract one second", "减少一秒"),
        ["Seconds"] = ("seconds (0–120)", "秒（0–120）"),
        ["CloseTray"] = ("Minimize to tray on close", "关闭时最小化到托盘"),
        ["MinTray"] = ("Hide in tray when minimized", "最小化时托盘显示"),
        ["Check"] = ("Check for updates", "检查新版本"),
        ["Quit"] = ("Exit", "退出工具"),
        ["Reset"] = ("Reset", "重置"),
        ["Progress"] = ("Download progress", "下载进度"),
        ["Source"] = ("Download from", "下载来源"),
        ["Auto"] = ("Auto (GitHub first)", "自动（优先直连）"),
        ["Direct"] = ("GitHub", "GitHub 直连"),
        ["Proxy"] = ("Mirror · gh-proxy.com", "加速 · gh-proxy.com"),
        ["Fast"] = ("Mirror · ghfast.top", "加速 · ghfast.top"),
        ["ProxyNet"] = ("Mirror · ghproxy.net", "加速 · ghproxy.net"),
        ["Cancel"] = ("Cancel", "取消"),
        ["Settings"] = ("Settings", "设置"),
        ["HideMenu"] = ("Hide tray icon", "隐藏托盘图标"),
        ["ExitMenu"] = ("Exit OutlookTray", "退出 OutlookTray"),
        ["Tip"] = ("OutlookTray · Double-click for settings", "OutlookTray · 双击打开设置"),
        ["Version"] = ("Version {0}", "版本 {0}"),
        ["StartupFailed"] = ("Could not change startup settings", "无法更改自启动设置"),
        ["ApplyFailed"] = ("Could not apply settings", "无法应用设置"),
        ["ResetTitle"] = ("Reset to defaults?", "重置为默认设置？"),
        ["ResetBody"] = ("This restores OutlookTray defaults and leaves Outlook settings unchanged.", "恢复默认设置（此操作不会更改 Outlook 的设置）"),
        ["ConfirmReset"] = ("Reset", "确认重置"),
        ["ResetDone"] = ("Defaults restored", "已恢复默认设置"),
        ["ResetFailed"] = ("Could not reset settings", "重置失败"),
        ["Available"] = ("Update available", "有新版本"),
        ["Checking"] = ("Checking…", "正在检查…"),
        ["NoUpdate"] = ("No updates available", "未发现新版本"),
        ["Current"] = ("You’re running version {0}.", "当前版本为 {0}。"),
        ["Setup"] = ("Installed", "安装版"),
        ["Portable"] = ("Portable", "绿色版"),
        ["ReleaseTitle"] = ("OutlookTray {0} is available", "OutlookTray {0} 可用"),
        ["ReleaseInfo"] = ("Current version {0}   ·   {1}   ·   {2:N0} KB\nOnly OutlookTray will restart. Outlook will stay open.", "当前版本 {0}   ·   {1}   ·   {2:N0} KB\n更新后仅重启 OutlookTray，Outlook 继续运行。"),
        ["Restart"] = ("Update and restart", "更新并重启"),
        ["Later"] = ("Later", "稍后"),
        ["MissingNotes"] = ("No release notes are available.", "此版本没有提供更新说明。"),
        ["CheckFailed"] = ("Could not check for updates", "检查更新失败"),
        ["Downloading"] = ("Downloading {0}", "正在下载 {0}"),
        ["DownloadHelp"] = ("The update will install automatically after verification.", "下载完成后将校验文件并自动更新。"),
        ["CancelDownload"] = ("Cancel download", "取消下载"),
        ["Connecting"] = ("Connecting…", "正在连接…"),
        ["Verifying"] = ("Verifying download", "正在校验文件"),
        ["UpdateFailed"] = ("Update failed", "更新失败"),
        ["OK"] = ("OK", "知道了"),
        ["CloseTitle"] = ("Close settings?", "关闭设置？"),
        ["CloseBody"] = ("OutlookTray will keep running in the background.\n\nUse the shortcut or run OutlookTray.exe again to reopen settings.", "OutlookTray 将继续在后台运行。\n\n可通过快捷方式或再次运行 OutlookTray.exe 打开设置。"),
        ["Close"] = ("Close settings", "关闭设置"),
        ["ProjectFailed"] = ("Could not open the project page", "无法打开项目主页"),
        ["ExitTitle"] = ("Exit OutlookTray?", "退出 OutlookTray？"),
        ["ExitBody"] = ("OutlookTray will stop managing the main window. Outlook will stay open.", "退出后将停止管理 Outlook 主窗口。Outlook 会继续运行。"),
        ["Notification"] = ("Open settings to see what’s new.", "点击打开设置，查看新版本。"),
        ["Metadata"] = ("Version information is unavailable. Try again later.", "暂时无法获取版本信息，请稍后再试。"),
        ["Integrity"] = ("The download failed verification. Please download it again.", "下载的文件未通过验证，请重新下载。"),
        ["Development"] = ("This build cannot update automatically. Download the latest release manually.", "当前版本不支持自动更新，请手动下载新版本。"),
        ["Timeout"] = ("The connection timed out. Check your network and try again.", "连接超时，请检查网络后重试。"),
        ["NotFound"] = ("The resource is missing or inaccessible (404). Try again later.", "资源不存在或无权访问（404），请稍后再试！"),
        ["Limit"] = ("Too many requests (429). Try again later.", "请求过于频繁（429），请稍后再试。"),
        ["Denied"] = ("Access denied (403). Try again later.", "暂时无法访问（403），请稍后再试。"),
        ["Unavailable"] = ("Service unavailable ({0}). Try again later.", "服务暂时不可用（{0}），请稍后再试。"),
        ["Offline"] = ("Cannot connect. Check your network and try again.", "无法连接服务器，请检查网络后重试。"),
        ["Browser"] = ("Check your default browser settings and try again.", "请检查默认浏览器设置后重试。"),
        ["Permission"] = ("Check your access permissions and try again.", "访问权限不足，请检查权限后重试。"),
        ["FileError"] = ("Cannot access the file. Check free space and close any app using it.", "无法读写文件，请检查磁盘空间或文件是否被占用。"),
        ["Unknown"] = ("The operation failed. Try again later.", "操作未完成，请稍后再试。"),
    };
}
