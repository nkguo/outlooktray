using OutlookTray.Common.Errors;
using OutlookTray.Configuration;
using OutlookTray.Localization;
using OutlookTray.Services;
using OutlookTray.Views;
using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Windows.Forms;
using static OutlookTray.Interop.NativeMethods;

namespace OutlookTray;

internal static class Program
{
    private static Preferences options = new();
    private static OutlookService? outlook;
    private static SettingsWindow? settings;
    private static NotifyIcon? tray;
    private const string InstanceName = @"Local\OutlookTray.330193c7-8dfe-4eec-8c7c-0ebeb93bb6fb";

    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            if (args is ["--check"]) return OutlookService.Check();
            if (args is ["--remove-notifications"])
            {
                NotificationService.Uninstall();
                return 0;
            }
            if (args is ["--updated", var parent, var nonce] && int.TryParse(parent, out int pid) &&
                pid > 0 && Guid.TryParseExact(nonce, "N", out var id))
            {
                UpdateService.FinishPortable(pid, id);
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
            bool activated = Array.Exists(args, arg => arg == NotificationService.ActivationArgument);
            bool show = args is [] or ["--settings"] || activated;
            if (args is ["--enable"]) Preferences.SetStartup(true);
            using var open = new EventWaitHandle(false, EventResetMode.AutoReset, NotificationService.SettingsEvent);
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
            using var service = new OutlookService(options);
            outlook = service;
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
                using var reminders = new NotificationService();

                async void CheckWhenReady(object? sender, EventArgs e)
                {
                    Application.Idle -= CheckWhenReady;
                    try
                    {
                        var release = await UpdateService.CheckAfterStartupAsync();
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
                service.Start(args is ["--startup"]);
                if (show) OpenSettings();
                Application.Run();
            }
            finally
            {
                tray = null;
                outlook = null;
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
        outlook?.Apply(value);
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
}
