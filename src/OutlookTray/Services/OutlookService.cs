using OutlookTray.Configuration;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using static OutlookTray.Interop.NativeMethods;

namespace OutlookTray.Services;

internal sealed class OutlookService : IDisposable
{
    private const string Host = "Outlook Host", Caption = "WebViewCaptionButton";
    private const int MouseLL = 14, LeftDown = 0x201, LeftUp = 0x202;
    private const int Root = 2, HitTest = 0x84, AbortIfHung = 2, CloseButton = 20;
    private const int SysCommand = 0x112, Minimize = 0xF020;
    private static readonly string Marker = "OutlookTray." + Guid.NewGuid();
    private readonly MouseProc callback;
    private readonly nint hook;
    private volatile Preferences options;
    private volatile bool stopped;
    private nint main;
    private bool consumeUp;

    internal OutlookService(Preferences preferences)
    {
        options = preferences;
        callback = OnMouse;
        hook = SetWindowsHookExW(MouseLL, callback, GetModuleHandleW(0), 0);
        if (hook == 0) throw new Win32Exception();
    }

    internal void Start(bool atSignIn)
    {
        new Thread(Watch) { IsBackground = true }.Start();
        if (atSignIn && options.LaunchOutlook)
            new Thread(InitializeOutlook) { IsBackground = true }.Start();
    }

    internal void Apply(Preferences value) => options = value;

    public void Dispose()
    {
        stopped = true;
        UnhookWindowsHookEx(hook);
        var h = Volatile.Read(ref main);
        if (h != 0) RemovePropW(h, Marker);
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

    private void Watch()
    {
        while (!stopped)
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

    private void InitializeOutlook()
    {
        try
        {
            var delayUntil = Environment.TickCount64 + options.DelaySeconds * 1000L;

            // A manual launch cancels this login's attempt, even if Outlook exits again.
            while (true)
            {
                if (stopped || !options.LaunchOutlook || OutlookRunning()) return;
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
            while (!stopped && Environment.TickCount64 < deadline && !outlook.HasExited)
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

    private void HideDuringStartup(nint h, Process outlook, bool minimized)
    {
        // Outlook may show its minimized window again while initializing the mailbox.
        var deadline = Environment.TickCount64 + 30000;
        while (!stopped && options.LaunchOutlook && Environment.TickCount64 < deadline && !outlook.HasExited)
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

    private nint OnMouse(int code, nint message, nint data)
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

    internal static int Check()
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
