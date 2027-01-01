using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace Win11SearchMenu.Services;

public record UpdateInfo(Version LatestVersion, string TagName, string ReleaseUrl, string? InstallerUrl, string ReleaseNotes);

public static class UpdateCheckService
{
    private const string LatestReleaseApi =
        "https://api.github.com/repos/jagernet30-droid/AnotherEverythingStart/releases/latest";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("AnotherEverythingStart-Updater/1.0");
        c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return c;
    }

    public static Version CurrentVersion
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v == null ? new Version(1, 0, 0) : new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    public static async Task<UpdateInfo?> CheckForUpdateAsync()
    {
        try
        {
            using var resp = await Http.GetAsync(LatestReleaseApi);
            if (!resp.IsSuccessStatusCode) return null;

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;

            string tag = root.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? "") : "";
            string htmlUrl = root.TryGetProperty("html_url", out var u)
                ? (u.GetString() ?? "https://github.com/jagernet30-droid/AnotherEverythingStart/releases")
                : "https://github.com/jagernet30-droid/AnotherEverythingStart/releases";

            string cleanTag = tag.Trim().TrimStart('v', 'V');
            if (!Version.TryParse(cleanTag, out var latest)) return null;
            var latestNorm = new Version(latest.Major, latest.Minor, Math.Max(0, latest.Build));

            if (latestNorm <= CurrentVersion) return null;

            string? installerUrl = null;
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in assets.EnumerateArray())
                {
                    string name = a.TryGetProperty("name", out var n) ? (n.GetString() ?? "") : "";
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                        a.TryGetProperty("browser_download_url", out var dl))
                    {
                        installerUrl = dl.GetString();
                        break;
                    }
                }
            }

            string rawNotes = root.TryGetProperty("body", out var b) ? (b.GetString() ?? "") : "";
            string cleanNotes = FormatReleaseNotes(rawNotes);

            return new UpdateInfo(latestNorm, tag, htmlUrl, installerUrl, cleanNotes);
        }
        catch
        {
            return null;
        }
    }

    private static string FormatReleaseNotes(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return "Bug fixes and improvements.";
        var lines = markdown
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => !l.StartsWith("#"))
            .Select(l => l.Replace("**", "").Replace("`", ""))
            .Select(l => l.StartsWith("- ") ? "• " + l[2..] : l)
            .Take(6);
        string text = string.Join(Environment.NewLine, lines);
        return string.IsNullOrWhiteSpace(text) ? "Bug fixes and improvements." : text;
    }

    public static async Task DownloadAndLaunchInstallerAsync(UpdateInfo info)
    {
        if (string.IsNullOrEmpty(info.InstallerUrl))
        {
            Process.Start(new ProcessStartInfo(info.ReleaseUrl) { UseShellExecute = true });
            return;
        }

        try
        {
            string fileName = $"AnotherEverythingStart-Setup-{info.LatestVersion}.exe";
            string dest = Path.Combine(Path.GetTempPath(), fileName);
            using var resp = await Http.GetAsync(info.InstallerUrl, HttpCompletionOption.ResponseHeadersRead);
            resp.EnsureSuccessStatusCode();
            await using (var fs = File.Create(dest))
            {
                await resp.Content.CopyToAsync(fs);
            }
            Process.Start(new ProcessStartInfo(dest) { UseShellExecute = true });
        }
        catch
        {
            Process.Start(new ProcessStartInfo(info.ReleaseUrl) { UseShellExecute = true });
        }
    }
}
