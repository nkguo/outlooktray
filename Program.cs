using OutlookTray.Common.Errors;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using static OutlookTray.Native;

namespace OutlookTray;

internal static class Program
{
    private static volatile Preferences options = new();
    private static SettingsWindow? settings;
    private static NotifyIcon? tray;
    private const string InstanceName = @"Local\OutlookTray.330193c7-8dfe-4eec-8c7c-0ebeb93bb6fb";
    private const string Host = "Outlook Host", Caption = "WebViewCaptionButton";
    private const int MouseLL = 14, LeftDown = 0x201, LeftUp = 0x202;
    private const int Root = 2, HitTest = 0x84, AbortIfHung = 2, CloseButton = 20;
    private const int SysCommand = 0x112, Minimize = 0xF020;
    private static readonly string Marker = "OutlookTray." + Guid.NewGuid();
    private static readonly MouseProc Callback = OnMouse;
    private static nint main;
    private static bool consumeUp;

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            if (args is ["--check"]) return Check();
            if (args is ["--remove-notifications"])
            {
                WindowsNotification.Uninstall();
                return 0;
            }
            if (args is ["--updated", var parent, var nonce] && int.TryParse(parent, out int pid) &&
                pid > 0 && Guid.TryParseExact(nonce, "N", out var id))
            {
                Updates.FinishPortable(pid, id);
                args = ["--settings"];
            }
            const string stopName = @"Local\OutlookTray.Stop";
            if (args is ["--disable"] or ["--stop"])
            {
                if (args[0] == "--disable") Preferences.SetStartup(false);
                if (EventWaitHandle.TryOpenExisting(stopName, out var signal))
                {
                    using (signal) signal.Set();
                    for (int i = 0; i < 50; i++)
                    {
                        Thread.Sleep(100);
                        if (!EventWaitHandle.TryOpenExisting(stopName, out var pending)) return 0;
                        pending.Dispose();
                    }
                    return 1;
                }
                return 0;
            }
            bool activated = Array.Exists(args, arg => arg == WindowsNotification.ActivationArgument);
            bool show = args is [] or ["--settings"] || activated;
            if (args is ["--enable"]) Preferences.SetStartup(true);
            using var open = new EventWaitHandle(false, EventResetMode.AutoReset, WindowsNotification.SettingsEvent);
            using var instance = new Mutex(false, InstanceName, out bool first);
            using var shared = MemoryMappedFile.CreateOrOpen(InstanceName + ".Pid", sizeof(int));
            using var owner = shared.CreateViewAccessor(0, sizeof(int));
            if (!first)
            {
                if (show)
                {
                    int primary = owner.ReadInt32(0);
                    if (primary > 0) AllowSetForegroundWindow(primary);
                    open.Set();
                }
                return 0;
            }
            // Older releases use the stop event as their single-instance guard.
            using var stop = new EventWaitHandle(false, EventResetMode.AutoReset, stopName, out bool created);
            if (!created)
            {
                if (show) open.Set();
                return 0;
            }
            owner.Write(0, Environment.ProcessId);
            options = Preferences.Load();
            UiText.Select(options.Language);
            var hook = SetWindowsHookExW(MouseLL, Callback, GetModuleHandleW(0), 0);
            if (hook == 0) throw new Win32Exception();
            try
            {
                using var icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                TrayMenu? menu = null;
                using var notification = new NotifyIcon
                {
                    Icon = icon,
                    Text = UiText.Get("Tip"),
                    Visible = !options.HideTrayIcon
                };
                notification.MouseUp += (_, e) =>
                {
                    if (e.Button != MouseButtons.Right) return;
                    menu ??= new TrayMenu(OpenSettings, ToggleStartup, HideTrayIcon, Exit);
                    menu.ShowAtCursor();
                };
                notification.MouseDoubleClick += (_, e) =>
                {
                    if (e.Button == MouseButtons.Left) OpenSettings();
                };
                tray = notification;
                using var reminders = new WindowsNotification();

                async void CheckWhenReady(object? sender, EventArgs e)
                {
                    Application.Idle -= CheckWhenReady;
                    try
                    {
                        var release = await Updates.CheckAfterStartupAsync();
                        if (release == null || args is not ["--startup"] || tray == null) return;

                        reminders.Show(release.Version);
                    }
                    catch (Exception ex)
                    {
                        Trace.WriteLine(ex.Message);
                    }
                }
                using var timer = new System.Windows.Forms.Timer { Interval = 200 };
                timer.Tick += (_, _) =>
                {
                    if (stop.WaitOne(0)) Exit();
                    else if (open.WaitOne(0)) OpenSettings();
                };
                timer.Start();
                Application.Idle += CheckWhenReady;
                new Thread(Watch) { IsBackground = true }.Start();
                if (show) OpenSettings();
                if (args is ["--startup"] && options.LaunchOutlook)
                    new Thread(InitializeOutlook) { IsBackground = true }.Start();
                Application.Run();
            }
            finally
            {
                tray = null;
                UnhookWindowsHookEx(hook);
                var h = Volatile.Read(ref main);
                if (h != 0) RemovePropW(h, Marker);
            }
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(UserErrors.Reason(ex), "OutlookTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    internal static void Exit()
    {
        settings?.CloseForExit();
        Application.ExitThread();
    }

    private static void Apply(Preferences value)
    {
        options = value;
        UiText.Select(value.Language);
        if (tray != null)
        {
            tray.Visible = !value.HideTrayIcon;
            tray.Text = UiText.Get("Tip");
        }
        settings?.SyncTrayVisibility(value.HideTrayIcon);
    }

    private static void HideTrayIcon()
    {
        try
        {
            var value = options with { HideTrayIcon = true };
            value.Save();
            Apply(value);
        }
        catch (Exception ex)
        {
            MessageBox.Show(UserErrors.Reason(ex), "OutlookTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void ToggleStartup()
    {
        try
        {
            Preferences.SetStartup(!Preferences.Startup);
            settings?.SyncStartup(Preferences.Startup);
        }
        catch (Exception ex)
        {
            MessageBox.Show(UserErrors.Reason(ex), "OutlookTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void OpenSettings()
    {
        if (settings == null)
        {
            settings = new SettingsWindow(options, Apply);
            settings.Closed += (_, _) => settings = null;
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(settings);
            settings.Show();
        }
        if (settings.WindowState == System.Windows.WindowState.Minimized)
            settings.WindowState = System.Windows.WindowState.Normal;
        settings.Activate();
    }

    // UI Automation stays off the hook thread. Normal interception requires the search control.
    private static nint FindMain(int? launchPid = null)
    {
        for (nint h = 0; (h = FindWindowExW(0, h, Host, null)) != 0;)
        {
            if (!IsWindowVisible(h) || GetWindow(h, Owner) != 0) continue;
            if (launchPid == null && IsIconic(h)) continue;
            try
            {
                GetWindowThreadProcessId(h, out int pid);
                if (launchPid != null && pid != launchPid) continue;
                using var process = Process.GetProcessById(pid);
                if (!process.ProcessName.Equals("olk", StringComparison.OrdinalIgnoreCase)) continue;
                // WebView2 can suspend its accessibility tree when started minimized.
                if (launchPid != null && IsIconic(h) && process.MainWindowHandle == h
                    && process.MainWindowTitle.EndsWith(" - Outlook", StringComparison.Ordinal)
                    && process.MainWindowTitle.Split(" - ") is ["邮件" or "Mail", { Length: > 0 }, "Outlook"])
                    return h;
                var window = AutomationElement.FromHandle(h);
                var search = new PropertyCondition(AutomationElement.AutomationIdProperty, "topSearchInput");
                if (window.FindFirst(TreeScope.Descendants, search) != null) return h;
            }
            catch (Exception ex) when (ex is ElementNotAvailableException or COMException
                or ArgumentException or InvalidOperationException or Win32Exception or TimeoutException)
            {
                // The window may have exited or changed its accessibility tree. Ignore and continue searching.
            }
        }
        return 0;
    }

    private static void HideIfMinimized(nint h, Process? launched = null)
    {
        if (!IsIconic(h) || !IsWindowVisible(h)) return;
        // Give Outlook's own tray handler priority. A restore cancels the fallback.
        Thread.Sleep(100);
        if (launched == null)
        {
            if (GetPropW(h, Marker) != 1) return;
        }
        else
        {
            GetWindowThreadProcessId(h, out int pid);
            if (launched.HasExited || launched.Id != pid) return;
        }
        if (GetWindow(h, Owner) == 0 && IsWindowVisible(h) && IsIconic(h))
            ShowWindowAsync(h, Hide);
    }

    private static void Watch()
    {
        while (true)
        {
            var h = Volatile.Read(ref main);
            // Window properties disappear on destruction, even when Windows reuses the handle.
            if (h == 0 || GetPropW(h, Marker) != 1)
            {
                h = FindMain();
                if (h != 0 && !SetPropW(h, Marker, 1)) h = 0;
                Volatile.Write(ref main, h);
            }
            if (h != 0 && options.MinimizeToTray) HideIfMinimized(h);
            Thread.Sleep(h == 0 ? 1000 : 150);
        }
    }

    private static bool OutlookRunning()
    {
        using var self = Process.GetCurrentProcess();
        var existing = Process.GetProcessesByName("olk");
        try
        {
            foreach (var p in existing)
                if (!p.HasExited && p.SessionId == self.SessionId) return true;
            return false;
        }
        finally
        {
            foreach (var p in existing) p.Dispose();
        }
    }

    private static void InitializeOutlook()
    {
        try
        {
            var delayUntil = Environment.TickCount64 + options.DelaySeconds * 1000L;

            // A manual launch cancels this login's attempt, even if Outlook exits again.
            while (true)
            {
                if (!options.LaunchOutlook || OutlookRunning()) return;
                var remaining = delayUntil - Environment.TickCount64;
                if (remaining <= 0) break;
                Thread.Sleep((int)Math.Min(250, remaining));
            }

            var alias = System.IO.Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "olk.exe");
            using var outlook = Process.Start(new ProcessStartInfo(alias)
            {
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Minimized
            });
            if (outlook == null) return;

            // Only manage this launch. A restore or a later user launch must stay visible.
            var deadline = Environment.TickCount64 + 90000;
            nint startedMinimized = 0;
            while (Environment.TickCount64 < deadline && !outlook.HasExited)
            {
                var candidate = FindWindowExW(0, 0, Host, null);
                if (candidate != 0 && IsIconic(candidate)) startedMinimized = candidate;
                var h = FindMain(outlook.Id);
                if (h != 0)
                {
                    GetWindowThreadProcessId(h, out int pid);
                    if (pid != outlook.Id || outlook.HasExited || Environment.TickCount64 >= deadline
                        || !IsWindowVisible(h) || (startedMinimized == h && !IsIconic(h))) return;
                    bool minimized = IsIconic(h);
                    if (minimized || PostMessageW(h, SysCommand, Minimize, 0))
                        HideDuringStartup(h, outlook, minimized);
                    return;
                }
                Thread.Sleep(80);
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            // A missing app alias or a concurrent exit must not disable normal close handling.
            Trace.WriteLine(ex.Message);
        }
    }

    private static void HideDuringStartup(nint h, Process outlook, bool minimized)
    {
        // Outlook may show its minimized window again while initializing the mailbox.
        var deadline = Environment.TickCount64 + 30000;
        while (options.LaunchOutlook && Environment.TickCount64 < deadline && !outlook.HasExited)
        {
            GetWindowThreadProcessId(h, out int pid);
            if (pid != outlook.Id || GetWindow(h, Owner) != 0) return;
            if (IsIconic(h))
            {
                minimized = true;
                HideIfMinimized(h, outlook);
            }
            else if (minimized || !IsWindowVisible(h)) return;
            Thread.Sleep(minimized ? 200 : 50);
        }
    }

    private static void WaitForMinimize(nint h)
    {
        for (int i = 0; i < 50 && IsWindowVisible(h) && !IsIconic(h); i++)
            Thread.Sleep(20);
        HideIfMinimized(h);
    }

    private static bool IsClose(nint h, Point pt)
    {
        var child = WindowFromPoint(pt);
        if (child == 0 || GetAncestor(child, Root) != h) return false;
        var name = new StringBuilder(64);
        GetClassNameW(child, name, name.Capacity);
        if (name.ToString() != Caption) return false;
        int coords = (pt.X & 0xffff) | (pt.Y << 16);
        return SendMessageTimeoutW(child, HitTest, 0, coords, AbortIfHung, 30, out var hit) != 0
            && hit == CloseButton;
    }

    private static nint OnMouse(int code, nint message, nint data)
    {
        if (code >= 0 && message == LeftDown)
        {
            consumeUp = false;
            var h = Volatile.Read(ref main);
            if (options.CloseToTray && h != 0 && GetPropW(h, Marker) == 1 && IsClose(h, Marshal.PtrToStructure<Point>(data))
                && PostMessageW(h, SysCommand, Minimize, 0))
            {
                consumeUp = true;
                if (!options.MinimizeToTray)
                    ThreadPool.QueueUserWorkItem(_ => WaitForMinimize(h));
                return 1;
            }
        }
        if (code >= 0 && message == LeftUp && consumeUp)
        {
            consumeUp = false;
            return 1;
        }
        return CallNextHookEx(0, code, message, data);
    }

    private static int Check()
    {
        nint h = FindMain();
        if (h == 0) return 2;
        nint bar = FindWindowExW(h, 0, Caption, null);
        if (!GetWindowRect(bar, out var rect)) return 3;
        for (int i = 0; i < 3; i++)
        {
            var pt = new Point
            {
                X = rect.Left + (2 * i + 1) * (rect.Right - rect.Left) / 6,
                Y = (rect.Top + rect.Bottom) / 2
            };
            if (IsClose(h, pt) != (i == 2)) return 4;
        }
        return 0;
    }
}
