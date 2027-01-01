using System.IO;
using System.Text.Json;

namespace Win11SearchMenu.Models;

public class AppUsageEntry
{
    public double Score { get; set; }
    public DateTime LastUsedUtc { get; set; } = DateTime.UtcNow;
}

public class AppSettings
{
    public double MenuWidth { get; set; } = 860;
    public double MenuHeight { get; set; } = 820;
    public double PreviewWidth { get; set; } = 250;
    public bool ShowPreviewPane { get; set; } = true;
    public bool GroupSearchResults { get; set; } = true;
    public bool InterceptWinKey { get; set; } = true;
    public bool InterceptWinS { get; set; } = true;
    public bool InterceptStartButton { get; set; } = true;
    public bool UseWindowsAccentColor { get; set; } = true;
    public bool PerformanceMode { get; set; } = true;
    public double AcrylicOpacity { get; set; } = 0.86;
    public int MaxEverythingResults { get; set; } = 60;
    public string DismissedUpdateTag { get; set; } = "";
    public Dictionary<string, int> AppLaunchCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, AppUsageEntry> AppUsage { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public double GetDecayedUsageScore(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        if (AppUsage.TryGetValue(name, out var entry) && entry.Score > 0)
        {
            double days = Math.Max(0, (DateTime.UtcNow - entry.LastUsedUtc).TotalDays);
            return entry.Score * Math.Pow(0.5, days / 14.0);
        }
        // Seamless fallback for existing flat launch counts
        if (AppLaunchCounts.TryGetValue(name, out int legacy) && legacy > 0)
            return legacy;
        return 0;
    }

    public void RecordUsage(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        double current = GetDecayedUsageScore(name);
        AppUsage[name] = new AppUsageEntry
        {
            Score = Math.Min(100.0, current + 1.0),
            LastUsedUtc = DateTime.UtcNow
        };
    }
    public List<string> ExcludedPaths { get; set; } = new()
    {
        @"C:\Windows\WinSxS",
        @"C:\Windows\System32\DriverStore",
        @"$Recycle.Bin",
        @"AppData\Local\Temp",
        @"AppData\Local\Packages"
    };
    public List<string> PinnedAppNames { get; set; } = new();
    public List<string> HiddenRecentApps { get; set; } = new();

    private static readonly string ConfigDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AnotherEverythingStart");
    public static string ConfigPath => Path.Combine(ConfigDir, "config.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch { }
        var def = new AppSettings();
        def.Save();
        return def;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }
        catch { }
    }
}
