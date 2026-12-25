using OutlookTray.Configuration;
using OutlookTray.Interop;
using OutlookTray.Localization;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace OutlookTray.Views;

internal partial class TrayMenu : ContextMenu
{
    internal TrayMenu(Action settings, Action startup, Action hide, Action exit)
    {
        InitializeComponent();
        SettingsItem.Click += (_, _) => settings();
        StartupItem.Click += (_, _) => startup();
        HideItem.Click += (_, _) => hide();
        ExitItem.Click += (_, _) => exit();
        Opened += (_, _) =>
        {
            // A tray popup has no owning WPF window to handle outside clicks.
            if (PresentationSource.FromVisual(this) is HwndSource popup)
                NativeMethods.SetForegroundWindow(popup.Handle);
        };
    }

    internal void ShowAtCursor()
    {
        UiText.Apply(Resources);
        StartupItem.IsChecked = Preferences.Startup;
        IsOpen = true;
    }
}
