using OutlookTray.Common.Errors;
using OutlookTray.Configuration;
using OutlookTray.Localization;
using OutlookTray.Services;
using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace OutlookTray.Views;

internal partial class SettingsWindow : Window
{
    private readonly Action<Preferences> apply;
    private Preferences active;
    private bool exiting;
    private CancellationTokenSource? download;
    private static string VersionText => UiText.Format("Version", UpdateService.Current);
    private readonly System.Windows.Threading.DispatcherTimer feedback = new() { Interval = TimeSpan.FromSeconds(3) };

    internal SettingsWindow(Preferences current, Action<Preferences> apply)
    {
        InitializeComponent();
        var icon = new IconBitmapDecoder(new Uri("pack://application:,,,/OutlookTray;component/Assets/OutlookTray.ico"),
            BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        Logo.Source = icon.Frames[^1];
        this.apply = apply;
        active = current;
        Startup.Click += (_, _) =>
        {
            bool enabled = Startup.IsChecked == true;
            try
            {
                Preferences.SetStartup(enabled);
                UpdateDelay();
            }
            catch (Exception ex)
            {
                SyncStartup(!enabled);
                ShowPrompt(UiText.Get("StartupFailed"), UserErrors.Reason(ex));
            }
        };
        Launch.Click += (_, _) => ApplyChange(active with { LaunchOutlook = Launch.IsChecked == true });
        HideIcon.Click += (_, _) => ApplyChange(active with { HideTrayIcon = HideIcon.IsChecked == true });
        CloseTray.Click += (_, _) => ApplyChange(active with { CloseToTray = CloseTray.IsChecked == true });
        MinTray.Click += (_, _) => ApplyChange(active with { MinimizeToTray = MinTray.IsChecked == true });
        Increase.Click += (_, _) => StepDelay(1);
        Decrease.Click += (_, _) => StepDelay(-1);
        Delay.TextChanged += (_, _) =>
        {
            UpdateSteps();
            if (ValidDelay(out int seconds) && seconds != active.DelaySeconds)
                ApplyChange(active with { DelaySeconds = seconds });
        };
        Delay.LostKeyboardFocus += (_, _) => Delay.Text = active.DelaySeconds.ToString();
        Delay.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Delay.Text = active.DelaySeconds.ToString();
                Delay.SelectAll();
                e.Handled = true;
                return;
            }
            if (e.Key is not (Key.Up or Key.Down)) return;
            StepDelay(e.Key == Key.Up ? 1 : -1);
            e.Handled = true;
        };
        feedback.Tick += (_, _) =>
        {
            feedback.Stop();
            Status.Text = VersionText;
        };
        Status.Text = VersionText;
        UpdateService.Changed += RefreshUpdateButton;
        RefreshUpdateButton();
        Closed += (_, _) =>
        {
            feedback.Stop();
            UpdateService.Changed -= RefreshUpdateButton;
            download?.Cancel();
        };
        Populate(current, Preferences.Startup);
        LanguagePicker.SelectionChanged += (_, _) =>
        {
            if (LanguagePicker.SelectedValue is string code && code != active.Language)
                ApplyChange(active with { Language = code });
        };
    }

    private void RefreshLanguage()
    {
        UiText.Select(active.Language);
        UiText.Apply(Resources);
        LanguagePicker.SelectedValue = active.Language;
        feedback.Stop();
        Status.Text = VersionText;
        if (CheckButton.IsEnabled) RefreshUpdateButton();
        else if (download == null) CheckLabel.Text = UiText.Get("Checking");
    }

    private void Populate(Preferences current, bool startup)
    {
        active = current;
        RefreshLanguage();
        HideIcon.IsChecked = current.HideTrayIcon;
        Launch.IsChecked = current.LaunchOutlook;
        Delay.Text = current.DelaySeconds.ToString();
        CloseTray.IsChecked = current.CloseToTray;
        MinTray.IsChecked = current.MinimizeToTray;
        SyncStartup(startup);
        UpdateSteps();
    }

    internal void SyncStartup(bool enabled)
    {
        Startup.IsChecked = enabled;
        UpdateDelay();
    }

    internal void SyncTrayVisibility(bool hidden)
    {
        if (active.HideTrayIcon != hidden) active = active with { HideTrayIcon = hidden };
        HideIcon.IsChecked = hidden;
    }

    private void ShowFeedback(string message)
    {
        feedback.Stop();
        Status.Text = "✓  " + message;
        feedback.Start();
    }

    private void UpdateDelay()
    {
        DelayRow.IsEnabled = Startup.IsChecked == true && Launch.IsChecked == true;
        if (!DelayRow.IsEnabled && !ValidDelay(out _)) Delay.Text = active.DelaySeconds.ToString();
    }

    private bool ValidDelay(out int value) => int.TryParse(Delay.Text, out value) && value is >= 0 and <= 120;

    private void UpdateSteps()
    {
        bool valid = ValidDelay(out int value);
        Increase.IsEnabled = !valid || value < 120;
        Decrease.IsEnabled = !valid || value > 0;
    }

    private void StepDelay(int step)
    {
        int value = ValidDelay(out int number) ? number : active.DelaySeconds;
        Delay.Text = Math.Clamp(value + step, 0, 120).ToString();
        Delay.CaretIndex = Delay.Text.Length;
    }

    private void ApplyChange(Preferences value)
    {
        try
        {
            value.Save();
        }
        catch (Exception ex)
        {
            Populate(active, Startup.IsChecked == true);
            ShowPrompt(UiText.Get("ApplyFailed"), UserErrors.Reason(ex));
            return;
        }
        bool changedLanguage = value.Language != active.Language;
        active = value;
        apply(value);
        if (changedLanguage) RefreshLanguage();
        UpdateDelay();
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        ShowPrompt(UiText.Get("ResetTitle"), UiText.Get("ResetBody"),
            UiText.Get("ConfirmReset"), RestoreDefaults);
    }

    private void RestoreDefaults()
    {
        try
        {
            var defaults = Preferences.RestoreDefaults();
            Populate(defaults, false);
            apply(defaults);
            SourceList.SelectedIndex = 0;
            ShowFeedback(UiText.Get("ResetDone"));
        }
        catch (Exception ex) { ShowPrompt(UiText.Get("ResetFailed"), UserErrors.Reason(ex)); }
    }

    private Action? accept;
    private IInputElement? previousFocus;

    private void RefreshUpdateButton()
    {
        bool available = UpdateService.Available != null;
        DownloadIcon.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        CheckLabel.Text = available ? UiText.Get("Available") : UiText.Get("Check");
    }

    private async void CheckUpdates(object sender, RoutedEventArgs e)
    {
        CheckButton.IsEnabled = false;
        try
        {
            if (UpdateService.Available == null) CheckLabel.Text = UiText.Get("Checking");
            var release = UpdateService.Available ?? await UpdateService.CheckAsync();
            if (!IsLoaded || !Editor.IsEnabled) return;
            if (release == null)
            {
                ShowPrompt(UiText.Get("NoUpdate"), UiText.Format("Current", UpdateService.Current));
                return;
            }
            var kind = release.Setup ? UiText.Get("Setup") : UiText.Get("Portable");
            ShowPrompt(UiText.Format("ReleaseTitle", release.Version),
                UiText.Format("ReleaseInfo", UpdateService.Current, kind, release.Size / 1024d),
                UiText.Get("Restart"), () => StartUpdate(release));
            DialogCard.Width = 396;
            Dismiss.Content = UiText.Get("Later");
            Notes.Text = release.Notes.Length == 0 ? UiText.Get("MissingNotes") : release.Notes;
            NotesScroll.ScrollToTop();
            ReleaseDetails.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            if (IsLoaded && Editor.IsEnabled)
                ShowPrompt(UiText.Get("CheckFailed"), UpdateErrors.Reason(ex));
        }
        finally
        {
            CheckButton.IsEnabled = true;
            RefreshUpdateButton();
        }
    }

    private async void StartUpdate(Release release)
    {
        using var cancellation = new CancellationTokenSource();
        download = cancellation;
        CheckButton.IsEnabled = false;
        ShowPrompt(UiText.Format("Downloading", release.Version), UiText.Get("DownloadHelp"), UiText.Get("CancelDownload"));
        DownloadPanel.Visibility = Visibility.Visible;
        DownloadBar.Value = 0;
        DownloadPercent.Text = "0%";
        DownloadInfo.Text = UiText.Get("Connecting");
        var progress = new Progress<DownloadProgress>(item =>
        {
            if (download != cancellation || cancellation.IsCancellationRequested) return;
            int percent = (int)(item.Received * 100L / release.Size);
            DownloadBar.Value = percent;
            DownloadPercent.Text = $"{percent}%";
            DownloadInfo.Text = $"{item.Host}   ·   {item.Received / 1024d:N0} / {release.Size / 1024d:N0} KB";
            PromptTitle.Text = percent == 100 ? UiText.Get("Verifying") : UiText.Format("Downloading", release.Version);
        });
        try
        {
            var data = await UpdateService.DownloadAsync(release, (DownloadSource)SourceList.SelectedIndex, progress, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            UpdateService.Install(release, data);
            Program.Exit();
        }
        catch (Exception ex)
        {
            if (cancellation.IsCancellationRequested || !IsLoaded) return;
            download = null;
            DismissPrompt(this, new RoutedEventArgs());
            ShowPrompt(UiText.Get("UpdateFailed"), UpdateErrors.Reason(ex));
        }
        finally
        {
            download = null;
            CheckButton.IsEnabled = true;
        }
    }

    private void ShowPrompt(string title, string body, string? button = null, Action? action = null)
    {
        previousFocus = Keyboard.FocusedElement;
        DialogCard.Width = 356;
        DownloadPanel.Visibility = Visibility.Collapsed;
        ReleaseDetails.Visibility = Visibility.Collapsed;
        Dismiss.Content = UiText.Get("Cancel");
        BodyScroll.ScrollToTop();
        accept = action;
        PromptTitle.Text = title;
        PromptBody.Text = body;
        Confirm.Content = button ?? UiText.Get("OK");
        Confirm.Tag = action == (Action)Program.Exit ? "Exit" : null;
        Dismiss.Visibility = action == null ? Visibility.Collapsed : Visibility.Visible;
        Editor.IsEnabled = false;
        Prompt.Visibility = Visibility.Visible;
        (action == null ? Confirm : Dismiss).Focus();
    }

    private void DismissPrompt(object sender, RoutedEventArgs e)
    {
        download?.Cancel();
        accept = null;
        Prompt.Visibility = Visibility.Collapsed;
        Editor.IsEnabled = true;
        Keyboard.Focus(previousFocus);
        previousFocus = null;
    }

    private void ConfirmPrompt(object sender, RoutedEventArgs e)
    {
        var action = accept;
        DismissPrompt(sender, e);
        action?.Invoke();
    }

    private void PromptKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || SourceList.IsDropDownOpen) return;
        e.Handled = true;
        DismissPrompt(sender, e);
    }

    internal void CloseForExit()
    {
        exiting = true;
        Close();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        base.OnClosing(e);
        if (exiting || e.Cancel) return;
        if (Prompt.Visibility == Visibility.Visible)
        {
            e.Cancel = true;
            DismissPrompt(this, new RoutedEventArgs());
            return;
        }
        if (!active.HideTrayIcon) return;
        e.Cancel = true;
        ShowPrompt(UiText.Get("CloseTitle"), UiText.Get("CloseBody"),
            UiText.Get("Close"), CloseForExit);
    }

    private void OpenProject(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(UpdateService.Project)
            {
                UseShellExecute = true
            });
        }
        catch (System.ComponentModel.Win32Exception) { ShowPrompt(UiText.Get("ProjectFailed"), UserErrors.Browser); }
    }

    private void Quit(object sender, RoutedEventArgs e)
    {
        ShowPrompt(UiText.Get("ExitTitle"), UiText.Get("ExitBody"),
            UiText.Get("Quit"), Program.Exit);
    }
}
