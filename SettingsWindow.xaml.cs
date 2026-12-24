using OutlookTray;
using OutlookTray.Common.Errors;
using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

internal partial class SettingsWindow : Window
{
    private readonly Action<Preferences> apply;
    private Preferences active;
    private bool exiting;
    private CancellationTokenSource? download;
    private static string VersionText => $"版本 {Updates.Current}";
    private readonly System.Windows.Threading.DispatcherTimer feedback = new() { Interval = TimeSpan.FromSeconds(3) };

    internal SettingsWindow(Preferences current, Action<Preferences> apply)
    {
        InitializeComponent();
        var icon = new IconBitmapDecoder(new Uri("pack://application:,,,/OutlookTray;component/OutlookTray.ico"),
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
                ShowPrompt("无法更改自启动设置", UserErrors.Reason(ex));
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
        Updates.Changed += RefreshUpdateButton;
        RefreshUpdateButton();
        Closed += (_, _) =>
        {
            feedback.Stop();
            Updates.Changed -= RefreshUpdateButton;
            download?.Cancel();
        };
        Populate(current, Preferences.Startup);
    }

    private void Populate(Preferences current, bool startup)
    {
        active = current;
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
            ShowPrompt("无法应用设置", UserErrors.Reason(ex));
            return;
        }
        active = value;
        apply(value);
        UpdateDelay();
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        ShowPrompt("重置为默认设置？", "恢复默认设置（此操作不会更改 Outlook 的设置）",
            "确认重置", RestoreDefaults);
    }

    private void RestoreDefaults()
    {
        try
        {
            var defaults = Preferences.RestoreDefaults();
            Populate(defaults, false);
            apply(defaults);
            SourceList.SelectedIndex = 0;
            ShowFeedback("已恢复默认设置");
        }
        catch (Exception ex) { ShowPrompt("重置失败", UserErrors.Reason(ex)); }
    }

    private Action? accept;
    private IInputElement? previousFocus;

    private void RefreshUpdateButton()
    {
        bool available = Updates.Available != null;
        DownloadIcon.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        CheckLabel.Text = available ? "有新版本" : "检查新版本";
    }

    private async void CheckUpdates(object sender, RoutedEventArgs e)
    {
        CheckButton.IsEnabled = false;
        try
        {
            if (Updates.Available == null) CheckLabel.Text = "正在检查…";
            var release = Updates.Available ?? await Updates.CheckAsync();
            if (!IsLoaded || !Editor.IsEnabled) return;
            if (release == null)
            {
                ShowPrompt("未发现新版本", $"当前版本为 {Updates.Current}。");
                return;
            }
            var kind = release.Setup ? "安装版" : "绿色版";
            ShowPrompt($"OutlookTray {release.Version} 可用",
                $"当前版本 {Updates.Current}   ·   {kind}   ·   {release.Size / 1024d:N0} KB\n更新后仅重启 OutlookTray，Outlook 继续运行。",
                "更新并重启", () => StartUpdate(release));
            DialogCard.Width = 396;
            Dismiss.Content = "稍后";
            Notes.Text = release.Notes.Length == 0 ? "此版本没有提供更新说明。" : release.Notes;
            NotesScroll.ScrollToTop();
            ReleaseDetails.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            if (IsLoaded && Editor.IsEnabled)
                ShowPrompt("检查更新失败", UpdateErrors.Reason(ex));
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
        ShowPrompt($"正在下载 {release.Version}", "下载完成后将校验文件并自动更新。", "取消下载");
        DownloadPanel.Visibility = Visibility.Visible;
        DownloadBar.Value = 0;
        DownloadPercent.Text = "0%";
        DownloadInfo.Text = "正在连接…";
        var progress = new Progress<DownloadProgress>(item =>
        {
            if (download != cancellation || cancellation.IsCancellationRequested) return;
            int percent = (int)(item.Received * 100L / release.Size);
            DownloadBar.Value = percent;
            DownloadPercent.Text = $"{percent}%";
            DownloadInfo.Text = $"{item.Host}   ·   {item.Received / 1024d:N0} / {release.Size / 1024d:N0} KB";
            PromptTitle.Text = percent == 100 ? "正在校验文件" : $"正在下载 {release.Version}";
        });
        try
        {
            var data = await Updates.DownloadAsync(release, (DownloadSource)SourceList.SelectedIndex, progress, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            Updates.Install(release, data);
            Program.Exit();
        }
        catch (Exception ex)
        {
            if (cancellation.IsCancellationRequested || !IsLoaded) return;
            download = null;
            DismissPrompt(this, new RoutedEventArgs());
            ShowPrompt("更新失败", UpdateErrors.Reason(ex));
        }
        finally
        {
            download = null;
            CheckButton.IsEnabled = true;
        }
    }

    private void ShowPrompt(string title, string body, string button = "知道了", Action? action = null)
    {
        previousFocus = Keyboard.FocusedElement;
        DialogCard.Width = 356;
        DownloadPanel.Visibility = Visibility.Collapsed;
        ReleaseDetails.Visibility = Visibility.Collapsed;
        Dismiss.Content = "取消";
        BodyScroll.ScrollToTop();
        accept = action;
        PromptTitle.Text = title;
        PromptBody.Text = body;
        Confirm.Content = button;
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
        ShowPrompt("关闭设置？", "OutlookTray 将继续在后台运行。\n\n可通过快捷方式或再次运行 OutlookTray.exe 打开设置。",
            "关闭设置", CloseForExit);
    }

    private void OpenProject(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Updates.Project)
            {
                UseShellExecute = true
            });
        }
        catch (System.ComponentModel.Win32Exception) { ShowPrompt("无法打开项目主页", UserErrors.Browser); }
    }

    private void Quit(object sender, RoutedEventArgs e)
    {
        ShowPrompt("退出 OutlookTray？", "退出后将停止管理 Outlook 主窗口。Outlook 会继续运行。",
            "退出工具", Program.Exit);
    }
}
