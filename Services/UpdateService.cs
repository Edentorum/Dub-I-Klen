using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DubIKlen.Models;

namespace DubIKlen.Services;

public sealed class UpdateService
{
    private const string Owner = "Edentorum";
    private const string Repo = "Dub-I-Klen";
    private const string AssetName = "dub-i-klen.exe";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DubIKlen/1.0");
        return client;
    }

    public string CurrentVersionText => Format(GetCurrentVersion());

    public string CurrentVersion => CurrentVersionText;

    public static Version GetCurrentVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0);
        return new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
    }

    public async Task<UpdateInfo?> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        var url = $"https://api.github.com/repos/{Owner}/{Repo}/releases?per_page=30";
        using var response = await Http.GetAsync(url, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;

        var current = GetCurrentVersion();
        var notesParts = new List<string>();
        var versions = new List<Version>();
        string? downloadUrl = null;
        Version? downloadVersion = null;

        foreach (var rel in doc.RootElement.EnumerateArray())
        {
            if (rel.TryGetProperty("draft", out var draft) && draft.GetBoolean()) continue;
            if (rel.TryGetProperty("prerelease", out var pre) && pre.GetBoolean()) continue;

            var tag = rel.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? string.Empty) : string.Empty;
            var ver = ParseVersion(tag);
            if (ver == null || ver <= current) continue;

            var body = rel.TryGetProperty("body", out var b) ? (b.GetString() ?? string.Empty) : string.Empty;
            versions.Add(ver);
            notesParts.Add($"Версия {Format(ver)}\n{body}".Trim());

            var assetUrl = FindAssetUrl(rel);
            if (assetUrl != null && (downloadVersion == null || ver > downloadVersion))
            {
                downloadVersion = ver;
                downloadUrl = assetUrl;
            }
        }

        if (versions.Count == 0 || downloadUrl == null) return null;

        var newest = versions.Max()!;
        return new UpdateInfo
        {
            Version = newest,
            VersionText = Format(newest),
            ReleaseNotes = string.Join("\n\n---\n\n", notesParts),
            DownloadUrl = downloadUrl,
            AssetName = AssetName
        };
    }

    private static string? FindAssetUrl(JsonElement release)
    {
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array) return null;
        foreach (var asset in assets.EnumerateArray())
        {
            var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (!string.Equals(name, AssetName, StringComparison.OrdinalIgnoreCase)) continue;
            return asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
        }
        return null;
    }

    private static Version? ParseVersion(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        var s = tag.Trim().TrimStart('v', 'V');
        var m = Regex.Match(s, @"^(\d+)\.(\d+)(?:\.(\d+))?");
        if (!m.Success) return null;
        var major = int.Parse(m.Groups[1].Value);
        var minor = int.Parse(m.Groups[2].Value);
        var build = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        return new Version(major, minor, build);
    }

    private static string Format(Version v) => $"{v.Major}.{v.Minor}.{v.Build}";

    public async Task<string> DownloadUpdateAsync(UpdateInfo info, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var dir = Path.Combine(Path.GetTempPath(), "DubIKlenUpdate");
        Directory.CreateDirectory(dir);
        var dest = Path.Combine(dir, AssetName);

        using var response = await Http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength ?? -1;

        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        await using var file = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
        {
            await file.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
            readTotal += read;
            if (total > 0) progress?.Report((int)(readTotal * 100 / total));
        }
        return dest;
    }

    public void StartUpdater(string newExePath, bool restartNow)
    {
        var currentExe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "dub-i-klen.exe");
        var dir = Path.Combine(Path.GetTempPath(), "DubIKlenUpdate");
        Directory.CreateDirectory(dir);

        var ps1 = Path.Combine(dir, "update.ps1");
        var pid = Environment.ProcessId;

        static string Q(string path) => "'" + path.Replace("'", "''") + "'";

        var script = "$ErrorActionPreference = 'SilentlyContinue'\r\n" +
                     $"Wait-Process -Id {pid} -ErrorAction SilentlyContinue\r\n" +
                     "Start-Sleep -Milliseconds 400\r\n" +
                     $"Copy-Item -LiteralPath {Q(newExePath)} -Destination {Q(currentExe)} -Force\r\n" +
                     (restartNow ? $"Start-Process -FilePath {Q(currentExe)}\r\n" : string.Empty) +
                     $"Remove-Item -LiteralPath {Q(ps1)} -Force -ErrorAction SilentlyContinue\r\n";

        File.WriteAllText(ps1, script, new UTF8Encoding(true));

        var psi = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-ExecutionPolicy");
        psi.ArgumentList.Add("Bypass");
        psi.ArgumentList.Add("-WindowStyle");
        psi.ArgumentList.Add("Hidden");
        psi.ArgumentList.Add("-File");
        psi.ArgumentList.Add(ps1);
        Process.Start(psi);
    }
}
