using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using static Native;

internal static class Program
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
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
            using var stop = new EventWaitHandle(false, EventResetMode.AutoReset,
                @"Local\OutlookTray.Stop", out bool first);
            if (args is ["--disable"])
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                key?.DeleteValue("OutlookTray", false);
                stop.Set();
                return 0;
            }
            if (args is ["--enable"])
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                key.SetValue("OutlookTray", $"\"{Environment.ProcessPath}\" --startup");
            }
            if (!first) return 0;
            var hook = SetWindowsHookExW(MouseLL, Callback, GetModuleHandleW(0), 0);
            if (hook == 0) throw new Win32Exception();
            try
            {
                using var timer = new System.Windows.Forms.Timer { Interval = 500 };
                timer.Tick += (_, _) => { if (stop.WaitOne(0)) Application.ExitThread(); };
                timer.Start();
                new Thread(Watch) { IsBackground = true }.Start();
                new Thread(() => InitializeOutlook(args is ["--startup"])) { IsBackground = true }.Start();
                Application.Run();
            }
            finally
            {
                UnhookWindowsHookEx(hook);
                var h = Volatile.Read(ref main);
                if (h != 0) RemovePropW(h, Marker);
            }
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "OutlookTray", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    // UI Automation stays off the hook thread. Normal interception requires the search control.
    private static nint FindMain(bool includeMinimized = false)
    {
        for (nint h = 0; (h = FindWindowExW(0, h, Host, null)) != 0;)
        {
            if (!IsWindowVisible(h) || (!includeMinimized && IsIconic(h))) continue;
            try
            {
                GetWindowThreadProcessId(h, out int pid);
                using var process = Process.GetProcessById(pid);
                if (!process.ProcessName.Equals("olk", StringComparison.OrdinalIgnoreCase)) continue;
                // WebView2 can suspend its accessibility tree when started minimized.
                if (includeMinimized && IsIconic(h) && process.MainWindowHandle == h
                    && process.MainWindowTitle.EndsWith(" - Outlook", StringComparison.Ordinal)
                    && process.MainWindowTitle.Split(" - ")[0] is "邮件" or "Mail")
                    return h;
                var window = AutomationElement.FromHandle(h);
                var search = new PropertyCondition(AutomationElement.AutomationIdProperty, "topSearchInput");
                if (window.FindFirst(TreeScope.Descendants, search) != null) return h;
            }
            catch (Exception ex) when (ex is ElementNotAvailableException or COMException
                or ArgumentException or InvalidOperationException or Win32Exception or TimeoutException) { }
        }
        return 0;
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
                Volatile.Write(ref main, h != 0 && SetPropW(h, Marker, 1) ? h : 0);
            }
            Thread.Sleep(1000);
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

    private static void InitializeOutlook(bool startup)
    {
        try
        {
            var delayUntil = Environment.TickCount64 + 5000;
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (OutlookRunning()) return;
            if (local.Length > 0)
                TraySettings.Enable(System.IO.Path.Combine(local, "Microsoft", "Olk", "UserSettings.json"), OutlookRunning);
            if (!startup) return;

            // A manual launch cancels this login's attempt, even if Outlook exits again.
            while (true)
            {
                if (OutlookRunning()) return;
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
            var deadline = Environment.TickCount64 + 30000;
            bool startedMinimized = false;
            while (Environment.TickCount64 < deadline && !outlook.HasExited)
            {
                var h = FindWindowExW(0, 0, Host, null);
                if (h != 0)
                {
                    GetWindowThreadProcessId(h, out int pid);
                    if (pid != outlook.Id) return;
                    if (IsIconic(h)) startedMinimized = true;
                    if (startedMinimized && !IsIconic(h)) return;
                    if (IsWindowVisible(h) && FindMain(includeMinimized: true) == h)
                    {
                        if (Environment.TickCount64 >= deadline || outlook.HasExited || !IsWindowVisible(h)) return;
                        if (startedMinimized && !IsIconic(h)) return;
                        // Outlook only runs its tray handler on a transition into minimized state.
                        // Queue both requests together without activating the window.
                        var input = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
                        GetLastInputInfo(ref input);
                        var before = input.Tick;
                        for (int attempt = 0; attempt < 3; attempt++)
                        {
                            if (outlook.HasExited || !IsWindowVisible(h) || !GetLastInputInfo(ref input)
                                || before != input.Tick) return;
                            if (IsIconic(h)) ShowWindowAsync(h, ShowNoActivate);
                            PostMessageW(h, SysCommand, Minimize, 0);
                            for (int i = 0; i < 10; i++)
                            {
                                Thread.Sleep(12);
                                if (!IsWindowVisible(h)) return;
                                if (!IsIconic(h)) break;
                            }
                        }
                        return;
                    }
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
            if (h != 0 && GetPropW(h, Marker) == 1 && IsClose(h, Marshal.PtrToStructure<Point>(data))
                && PostMessageW(h, SysCommand, Minimize, 0))
            {
                consumeUp = true;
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
            var pt = new Point { X = rect.Left + (2*i+1)*(rect.Right-rect.Left)/6,
                Y = (rect.Top+rect.Bottom)/2 };
            if (IsClose(h, pt) != (i == 2)) return 4;
        }
        return 0;
    }
}
