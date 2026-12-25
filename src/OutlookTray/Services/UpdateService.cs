using OutlookTray.Configuration;
using Microsoft.Win32;
using OutlookTray.Common.Errors;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OutlookTray.Services;

internal enum DownloadSource
{ Auto, Direct, GhProxy, GhFast, GhProxyNet }

internal record Release(Version Version, string Notes, string Url, int Size, string Hash, bool Setup);
internal readonly record struct DownloadProgress(string Host, int Received);

internal static class UpdateService
{
    internal const string Project = "https://github.com/nkguo/outlooktray";
    private const string Latest = "https://api.github.com/repos/nkguo/outlooktray/releases/latest";
    private const string GhProxy = "https://gh-proxy.com/";
    private const string GhFast = "https://ghfast.top/";
    private const string GhProxyNet = "https://ghproxy.net/";
    private const int MaxBytes = 32 * 1024 * 1024;
    private static readonly HttpClient Client = new() { MaxResponseContentBufferSize = MaxBytes };
    internal static readonly Version Current = Version.Parse(typeof(UpdateService).Assembly.GetName().Version!.ToString(3));
    private const string ExecutableName = "OutlookTray.exe";
    private static readonly string Exe = Environment.ProcessPath!;
    private static readonly string Folder = Path.GetDirectoryName(Exe)!;
    private static Task<Release?>? pending;
    internal static Release? Available { get; private set; }
    private static bool manuallyChecked;

    internal static event Action? Changed;

    static UpdateService() => Client.DefaultRequestHeaders.UserAgent.ParseAdd($"OutlookTray/{Current}");

    private static bool Installed()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NickGuo.OutlookTray_is1");
        return key?.GetValue("InstallLocation") is string path &&
            string.Equals(Path.Combine(path, ExecutableName), Exe, StringComparison.OrdinalIgnoreCase);
    }

    internal static async Task<Release?> CheckAfterStartupAsync()
    {
        await Task.Delay(TimeSpan.FromSeconds(30));
        if (manuallyChecked) return null;
        var release = await CheckLatestAsync();
        return manuallyChecked ? null : release;
    }

    internal static Task<Release?> CheckAsync()
    {
        manuallyChecked = true;
        return CheckLatestAsync();
    }

    // Called on the UI thread. A manual check can join the startup request.
    private static async Task<Release?> CheckLatestAsync()
    {
        var request = pending ??= FetchAsync();
        try
        {
            var result = await request;
            if (pending == request)
            {
                Available = result;
                Changed?.Invoke();
            }
            return result;
        }
        finally { if (pending == request) pending = null; }
    }

    private static async Task<Release?> FetchAsync()
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var response = await Client.GetAsync(Latest, timeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return Parse(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false), Installed());
        }
        catch (Exception primary) when (IsFetchError(primary))
        {
            using var retry = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            string json = await Client.GetStringAsync(Project + "/releases/latest/download/update.json", retry.Token)
                .ConfigureAwait(false);
            return Parse(json, Installed());
        }
    }

    private static bool IsFetchError(Exception e) => e is HttpRequestException or OperationCanceledException
        or JsonException or InvalidDataException or System.Collections.Generic.KeyNotFoundException
        or InvalidOperationException or FormatException;

    internal static Release? Parse(string json, bool setup)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()) return null;
        string tag = root.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v'), out var version) || tag != $"v{version}" ||
            version.Build < 0 || version.Revision >= 0) throw new InvalidDataException(UpdateErrors.Metadata);
        if (version <= Current) return null;
        string name = setup ? $"OutlookTray-{version}-Setup-x64.exe" : ExecutableName;
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != name) continue;
            int size = asset.GetProperty("size").GetInt32();
            if (size is <= 0 or > MaxBytes || !asset.TryGetProperty("digest", out var digest) ||
                digest.GetString() is not { Length: 71 } hash || !hash.StartsWith("sha256:", StringComparison.Ordinal) ||
                !hash[7..].All(Uri.IsHexDigit)) break;
            string notes = root.GetProperty("body").GetString()?.Trim() ?? "";
            return new(version, notes, $"{Project}/releases/download/{tag}/{name}", size, hash[7..], setup);
        }
        throw new InvalidDataException(UpdateErrors.Metadata);
    }

    internal static async Task<byte[]> DownloadAsync(Release release, DownloadSource source,
        IProgress<DownloadProgress> progress, CancellationToken token)
    {
        string[] prefixes = source switch
        {
            DownloadSource.Direct => [""],
            DownloadSource.GhProxy => [GhProxy],
            DownloadSource.GhFast => [GhFast],
            DownloadSource.GhProxyNet => [GhProxyNet],
            _ => ["", GhProxy, GhFast, GhProxyNet]
        };
        for (int i = 0; ; i++)
        {
            token.ThrowIfCancellationRequested();
            bool last = i == prefixes.Length - 1;
            try
            {
                return await GetVerifiedAsync(release, new Uri(prefixes[i] + release.Url), last ? 60 : 12, progress, token)
                    .ConfigureAwait(false);
            }
            catch (Exception e) when (!last && !token.IsCancellationRequested &&
                e is HttpRequestException or OperationCanceledException or InvalidDataException or IOException)
            {
                // Ignore and try the next prefix.
            }
        }
    }

    private static async Task<byte[]> GetVerifiedAsync(Release release, Uri url, int seconds,
        IProgress<DownloadProgress> progress, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        progress.Report(new(url.Host, 0));
        using var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is long length && length != release.Size)
            throw new InvalidDataException(UpdateErrors.Integrity);

        using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
        byte[] data = new byte[release.Size];
        int received = 0, lastPercent = 0;
        while (received < data.Length)
        {
            var buffer = data.AsMemory(received, Math.Min(32768, data.Length - received));
            int count = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false);
            if (count == 0) throw new InvalidDataException(UpdateErrors.Integrity);
            received += count;
            int percent = (int)(received * 100L / data.Length);
            if (percent > lastPercent)
            {
                lastPercent = percent;
                progress.Report(new(url.Host, received));
            }
        }
        if (await stream.ReadAsync(new byte[1], timeout.Token).ConfigureAwait(false) != 0 ||
            !Convert.ToHexString(SHA256.HashData(data)).Equals(release.Hash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(UpdateErrors.Integrity);
        return data;
    }

    internal static void Install(Release release, byte[] data)
    {
        if (typeof(UpdateService).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().All(a => a.Key != "SingleFile"))
            throw new InvalidOperationException(UpdateErrors.Development);

        var id = Guid.NewGuid().ToString("N");
        string staged = release.Setup
            ? Path.Combine(Directory.CreateTempSubdirectory("OutlookTray-").FullName, "Setup.exe")
            : Path.Combine(Folder, $".OutlookTray-{id}.tmp");
        using (var file = new FileStream(staged, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            file.Write(data);

        try
        {
            if (release.Setup)
            {
                var setup = new ProcessStartInfo(staged) { WorkingDirectory = Folder };
                setup.ArgumentList.Add("/SILENT");
                setup.ArgumentList.Add("/NORESTART");
                setup.ArgumentList.Add("/DIR=" + Folder);
                setup.ArgumentList.Add(Preferences.Startup ? "/TASKS=autostart" : "/TASKS=!autostart");
                setup.ArgumentList.Add("/OUTLOOKTRAYUPDATE=1");
                Process.Start(setup)!.Dispose();
                return;
            }

            // Windows permits renaming a running image, but not overwriting it.
            string backup = Exe + "." + id + ".old";
            File.Move(Exe, backup);
            try
            {
                File.Move(staged, Exe);
                Process.Start(Exe, $"--updated {Environment.ProcessId} {id}")!.Dispose();
            }
            catch
            {
                File.Move(backup, Exe, true);
                throw;
            }
        }
        catch
        {
            if (File.Exists(staged)) File.Delete(staged);
            throw;
        }
    }

    internal static void FinishPortable(int pid, Guid id)
    {
        try
        {
            using var previous = Process.GetProcessById(pid);
            if (!previous.WaitForExit(10000)) return;
        }
        catch (ArgumentException)
        {
            // Previous instance already exited.
        }
        try { File.Delete(Exe + "." + id.ToString("N") + ".old"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Ignore errors when deleting the backup file.
        }
    }
}
