using OutlookTray.Localization;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace OutlookTray.Services;

internal sealed class NotificationService : IDisposable
{
    internal const string SettingsEvent = @"Local\OutlookTray.Settings";
    internal const string ActivationArgument = "-ToastActivated";
    private const string AppId = "NickGuo.OutlookTray";
    private const string ActivatorId = "{DD64B202-6E35-41A8-B647-DF83F044F170}";
    private const string Identity = @"Software\Classes\AppUserModelId\" + AppId;
    private const string Server = @"Software\Classes\CLSID\" + ActivatorId + @"\LocalServer32";
    private static string Command => $"\"{Environment.ProcessPath}\" {ActivationArgument}";
    private uint cookie;
    private ToastRuntime? apartment;

    internal NotificationService()
    {
        // A previous notification can still be clicked after a restart.
        try
        {
            if (OwnsRegistration()) Listen();
        }
        catch (Exception ex) { Trace.WriteLine(ex.Message); }
    }

    private static bool OwnsRegistration()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Server);
        return string.Equals(key?.GetValue(null) as string, Command, StringComparison.OrdinalIgnoreCase);
    }

    private void Listen()
    {
        if (cookie != 0) return;
        apartment ??= new ToastRuntime();
        var clsid = new Guid(ActivatorId);
        const uint localServer = 4, multipleUse = 1;
        Marshal.ThrowExceptionForHR(CoRegisterClassObject(ref clsid, new ToastActivator(),
            localServer, multipleUse, out cookie));
    }

    internal void Show(Version version)
    {
        using var runtime = new ToastRuntime();
        var toast = runtime.CreateToast(version);
        Listen();
        using (var key = Registry.CurrentUser.CreateSubKey(Server))
            key.SetValue(null, Command);
        using (var key = Registry.CurrentUser.CreateSubKey(Identity))
        {
            key.SetValue("DisplayName", "OutlookTray");
            key.SetValue("CustomActivator", ActivatorId);
        }
        runtime.Show(toast, AppId);
    }

    internal static void Uninstall()
    {
        if (!OwnsRegistration()) return;
        try
        {
            using var runtime = new ToastRuntime();
            runtime.Clear(AppId);
        }
        catch (Exception ex) { Trace.WriteLine(ex.Message); }
        Registry.CurrentUser.DeleteSubKey(Identity, false);
        Registry.CurrentUser.DeleteSubKey(Server, false);
        using var parent = Registry.CurrentUser.OpenSubKey(@"Software\Classes\CLSID", true);
        using var clsid = parent?.OpenSubKey(ActivatorId);
        if (clsid is { SubKeyCount: 0, ValueCount: 0 }) parent!.DeleteSubKey(ActivatorId, false);
    }

    public void Dispose()
    {
        if (cookie != 0) CoRevokeClassObject(cookie);
        cookie = 0;
        apartment?.Dispose();
        apartment = null;
    }

    [DllImport("ole32.dll")]
    private static extern int CoRegisterClassObject(ref Guid clsid, [MarshalAs(UnmanagedType.IUnknown)] object factory,
        uint context, uint flags, out uint cookie);

    [DllImport("ole32.dll")]
    private static extern int CoRevokeClassObject(uint cookie);

    // WinRT ABI: the six IUnknown/IInspectable methods precede each interface's own slots.
    private sealed class ToastRuntime : IDisposable
    {
        private const int First = 6;
        private const string Manager = "Windows.UI.Notifications.ToastNotificationManager";
        private readonly Stack<nint> references = new();

        internal ToastRuntime() => Marshal.ThrowExceptionForHR(RoInitialize(0)); // UI thread (STA)

        internal nint CreateToast(Version version)
        {
            using var xmlClass = new HString("Windows.Data.Xml.Dom.XmlDocument");
            var xml = Keep(RoActivateInstance(xmlClass.Value, out var instance), instance);
            var io = Query(xml, "6cd0e74e-ee65-4489-9ebf-ca43e87ba637"); // IXmlDocumentIO
            using var text = new HString($"<toast><visual><binding template=\"ToastGeneric\">" +
                $"<text>{UiText.Format("ReleaseTitle", version)}</text><text>{UiText.Get("Notification")}</text></binding></visual></toast>");
            Call(io, First, text.Value); // LoadXml
            var doc = Query(xml, "f7f3a506-1e87-42d6-bcfb-b8c809fa5494"); // IXmlDocument
            var factory = Factory("Windows.UI.Notifications.ToastNotification", "04124b20-82c6-4229-b109-fd9ed4662b53");
            var toast = Create(factory, First, doc);
            var toast2 = Query(toast, "9dfb9fd1-143a-490e-90bf-b9fba7132de7");
            using var tag = new HString("update");
            Call(toast2, First, tag.Value); // IToastNotification2.put_Tag
            return toast;
        }

        internal void Show(nint toast, string appId)
        {
            var manager = Factory(Manager, "50ac103f-d235-4598-bbef-98fe4d1a3ad4");
            using var id = new HString(appId);
            var notifier = Create(manager, First + 1, id.Value); // CreateToastNotifierWithId
            Call(notifier, First, toast); // IToastNotifier.Show
        }

        internal void Clear(string appId)
        {
            var manager = Factory(Manager, "7ab93c52-0e48-4750-ba9d-1a4113981847");
            var history = Keep(Method<GetObject>(manager, First)(manager, out var value), value);
            using var id = new HString(appId);
            Call(history, First + 6, id.Value); // IToastNotificationHistory.ClearWithId
        }

        private nint Factory(string name, string iid)
        {
            using var type = new HString(name);
            var guid = new Guid(iid);
            return Keep(RoGetActivationFactory(type.Value, ref guid, out var value), value);
        }

        private nint Query(nint obj, string iid)
        {
            var guid = new Guid(iid);
            return Keep(Marshal.QueryInterface(obj, in guid, out var value), value);
        }

        private nint Keep(int hr, nint value)
        {
            Marshal.ThrowExceptionForHR(hr);
            references.Push(value);
            return value;
        }

        private delegate int Invoke(nint self, nint arg);
        private delegate int CreateObject(nint self, nint arg, out nint result);
        private delegate int GetObject(nint self, out nint result);

        private static T Method<T>(nint obj, int slot) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size));

        private static void Call(nint obj, int slot, nint arg) =>
            Marshal.ThrowExceptionForHR(Method<Invoke>(obj, slot)(obj, arg));

        private nint Create(nint obj, int slot, nint arg) =>
            Keep(Method<CreateObject>(obj, slot)(obj, arg, out var value), value);

        public void Dispose()
        {
            while (references.TryPop(out var obj)) Marshal.Release(obj);
            RoUninitialize();
        }

        private sealed class HString : IDisposable
        {
            internal readonly nint Value;
            internal HString(string text) =>
                Marshal.ThrowExceptionForHR(WindowsCreateString(text, text.Length, out Value));
            public void Dispose() => WindowsDeleteString(Value);
        }

        [DllImport("combase.dll")] private static extern int RoInitialize(int type);
        [DllImport("combase.dll")] private static extern void RoUninitialize();
        [DllImport("combase.dll")] private static extern int RoActivateInstance(nint name, out nint instance);
        [DllImport("combase.dll")] private static extern int RoGetActivationFactory(nint name, ref Guid iid, out nint factory);
        [DllImport("combase.dll")] private static extern int WindowsCreateString(
            [MarshalAs(UnmanagedType.LPWStr)] string value, int length, out nint result);
        [DllImport("combase.dll")] private static extern int WindowsDeleteString(nint value);
    }
}

[ComVisible(true), Guid("00000001-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IToastClassFactory
{
    [PreserveSig] int CreateInstance(nint outer, ref Guid iid, out nint instance);
    [PreserveSig] int LockServer(int locked);
}

[ComVisible(true), Guid("53E31837-6600-4A81-9395-75CFFE746F94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface INotificationActivationCallback
{
    void Activate(nint appId, nint arguments, nint inputs, uint count);
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class ToastActivator : IToastClassFactory, INotificationActivationCallback
{
    public int CreateInstance(nint outer, ref Guid iid, out nint instance)
    {
        instance = 0;
        if (outer != 0) return unchecked((int)0x80040110); // CLASS_E_NOAGGREGATION
        var unknown = Marshal.GetIUnknownForObject(this);
        try { return Marshal.QueryInterface(unknown, in iid, out instance); }
        finally { Marshal.Release(unknown); }
    }

    public int LockServer(int locked) => 0;

    public void Activate(nint appId, nint arguments, nint inputs, uint count)
    {
        if (EventWaitHandle.TryOpenExisting(NotificationService.SettingsEvent, out var signal))
            using (signal) signal.Set();
    }
}
