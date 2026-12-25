using System;
using System.Runtime.InteropServices;
using System.Text;

namespace OutlookTray.Interop;

internal static class NativeMethods
{
    [DllImport("user32")]
    internal static extern bool AllowSetForegroundWindow(int processId);

    [DllImport("user32")]
    internal static extern bool SetForegroundWindow(nint window);

    internal const int Hide = 0;
    internal const int Owner = 4;

    [DllImport("user32")]
    internal static extern nint GetWindow(nint window, int command);

    [DllImport("user32")]
    internal static extern bool ShowWindowAsync(nint window, int command);

    internal delegate nint MouseProc(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point
    { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    { public int Left, Top, Right, Bottom; }

    [DllImport("user32", SetLastError = true)]
    internal static extern nint SetWindowsHookExW(int id, MouseProc proc, nint module, uint thread);

    [DllImport("kernel32")]
    internal static extern nint GetModuleHandleW(nint name);

    [DllImport("user32")]
    internal static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32")]
    internal static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32")]
    internal static extern nint WindowFromPoint(Point pt);

    [DllImport("user32")]
    internal static extern nint GetAncestor(nint window, int flags);

    [DllImport("user32")]
    internal static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32")]
    internal static extern uint GetWindowThreadProcessId(nint window, out int pid);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    internal static extern int GetClassNameW(nint window, StringBuilder name, int length);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    internal static extern nint FindWindowExW(nint parent, nint after, string? cls, string? title);

    [DllImport("user32")]
    internal static extern nint SendMessageTimeoutW(nint window, int msg, nint wp, nint lp,
        int flags, int timeout, out nint result);

    [DllImport("user32")]
    internal static extern bool PostMessageW(nint window, int msg, nint wp, nint lp);

    [DllImport("user32")]
    internal static extern bool IsWindowVisible(nint window);

    [DllImport("user32")]
    internal static extern bool IsIconic(nint window);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    internal static extern bool SetPropW(nint window, string name, nint value);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    internal static extern nint GetPropW(nint window, string name);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    internal static extern nint RemovePropW(nint window, string name);
}
