using Microsoft.Win32;
using System;
using System.IO;
using System.Text.Json;

namespace OutlookTray.Configuration;

internal sealed record Preferences(bool LaunchOutlook = true, int DelaySeconds = 5,
    bool CloseToTray = true, bool MinimizeToTray = true, bool HideTrayIcon = false, string Language = "auto")
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OutlookTray");
    private static readonly string FilePath = Path.Combine(DirectoryPath, "settings.json");
    private static string Command => $"\"{Environment.ProcessPath}\" --startup";

    internal static bool Startup
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Run);
            return string.Equals(key?.GetValue("OutlookTray") as string, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static void SetStartup(bool enable)
    {
        if (Startup == enable) return;
        using var key = Registry.CurrentUser.CreateSubKey(Run);
        if (enable) key.SetValue("OutlookTray", Command);
        else key.DeleteValue("OutlookTray", false);
    }

    internal static Preferences Load()
    {
        try
        {
            var value = JsonSerializer.Deserialize<Preferences>(File.ReadAllBytes(FilePath));
            if (value is not null) return value with
            {
                DelaySeconds = Math.Clamp(value.DelaySeconds, 0, 120),
                Language = value.Language is "zh" or "en" ? value.Language : "auto"
            };
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // Ignore JSON serialization errors
        }
        return new();
    }

    internal static Preferences RestoreDefaults()
    {
        var defaults = new Preferences();
        bool wasEnabled = Startup;
        if (wasEnabled) SetStartup(false);
        try { defaults.Save(); }
        catch
        {
            if (wasEnabled) SetStartup(true);
            throw;
        }
        return defaults;
    }

    internal void Save()
    {
        Directory.CreateDirectory(DirectoryPath);
        var temp = FilePath + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(this));
        File.Move(temp, FilePath, true);
    }
}
