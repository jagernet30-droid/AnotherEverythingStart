using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Win11SearchMenu.Models;

namespace Win11SearchMenu.Services;

public class EverythingService
{
    private const uint EVERYTHING_REQUEST_FILE_NAME = 0x00000001;
    private const uint EVERYTHING_REQUEST_PATH = 0x00000002;
    private const uint EVERYTHING_REQUEST_FULL_PATH_AND_FILE_NAME = 0x00000004;
    private const uint EVERYTHING_REQUEST_SIZE = 0x00000010;
    private const uint EVERYTHING_REQUEST_DATE_MODIFIED = 0x00000040;
    private const uint EVERYTHING_SORT_DATE_MODIFIED_DESCENDING = 14;

    [DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
    private static extern uint Everything_SetSearchW(string lpSearchString);
    [DllImport("Everything64.dll")]
    private static extern void Everything_SetRequestFlags(uint dwRequestFlags);
    [DllImport("Everything64.dll")]
    private static extern void Everything_SetMax(uint dwMax);
    [DllImport("Everything64.dll")]
    private static extern void Everything_SetSort(uint dwSortType);
    [DllImport("Everything64.dll")]
    private static extern bool Everything_QueryW(bool bWait);
    [DllImport("Everything64.dll")]
    private static extern uint Everything_GetNumResults();
    [DllImport("Everything64.dll", CharSet = CharSet.Unicode)]
    private static extern void Everything_GetResultFullPathNameW(uint nIndex, StringBuilder lpString, uint nMaxCount);
    [DllImport("Everything64.dll")]
    private static extern bool Everything_IsFolderResult(uint nIndex);
    [DllImport("Everything64.dll")]
    private static extern bool Everything_GetResultSize(uint nIndex, out long lpFileSize);
    [DllImport("Everything64.dll")]
    private static extern bool Everything_GetResultDateModified(uint nIndex, out long lpFileTime);
    [DllImport("Everything64.dll")]
    private static extern uint Everything_GetLastError();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowW(string lpClassName, string? lpWindowName);

    public bool IsEverythingRunning() => FindWindowW("EVERYTHING_TASKBAR_NOTIFICATION", null) != IntPtr.Zero;

    public void EnsureEverythingStarted()
    {
        if (IsEverythingRunning()) return;
        string[] candidates =
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Everything", "Everything.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Everything", "Everything.exe"),
        };
        foreach (var exe in candidates)
        {
            if (File.Exists(exe))
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, "-startup")
                    {
                        UseShellExecute = true
                    });
                }
                catch { }
                return;
            }
        }
    }

    private readonly object _lock = new();

    public List<SearchItem> Search(string query, AppSettings settings, string filterMode = "All")
    {
        var results = new List<SearchItem>();
        if (string.IsNullOrWhiteSpace(query)) return results;

        var trimmed = query.Trim();
        var sbQuery = new StringBuilder();

        if (filterMode == "Files") sbQuery.Append("file: ");
        else if (filterMode == "Folders") sbQuery.Append("folder: ");

        sbQuery.Append(trimmed);

        // Apply user-configured exclusions directly in the Everything query for instant speed
        foreach (var ex in settings.ExcludedPaths)
        {
            if (!string.IsNullOrWhiteSpace(ex))
                sbQuery.Append($" !\"{ex.Trim()}\"");
        }

        lock (_lock)
        {
            try
            {
                Everything_SetSearchW(sbQuery.ToString());
                Everything_SetRequestFlags(
                    EVERYTHING_REQUEST_FILE_NAME |
                    EVERYTHING_REQUEST_PATH |
                    EVERYTHING_REQUEST_FULL_PATH_AND_FILE_NAME |
                    EVERYTHING_REQUEST_SIZE |
                    EVERYTHING_REQUEST_DATE_MODIFIED);
                // Fetch a larger candidate pool sorted by recent modification, then rank by exact relevance
                uint poolSize = (uint)Math.Max(150, settings.MaxEverythingResults * 3);
                Everything_SetMax(poolSize);
                Everything_SetSort(EVERYTHING_SORT_DATE_MODIFIED_DESCENDING);

                if (!Everything_QueryW(true))
                    return results;

                uint count = Everything_GetNumResults();
                var pathBuf = new StringBuilder(1024);
                string qLower = trimmed.ToLowerInvariant();
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

                for (uint i = 0; i < count; i++)
                {
                    pathBuf.Clear();
                    Everything_GetResultFullPathNameW(i, pathBuf, (uint)pathBuf.Capacity);
                    string fullPath = pathBuf.ToString();
                    if (string.IsNullOrEmpty(fullPath)) continue;

                    bool isFolder = Everything_IsFolderResult(i);
                    string name = Path.GetFileName(fullPath);
                    if (string.IsNullOrEmpty(name)) name = fullPath;
                    string dir = Path.GetDirectoryName(fullPath) ?? "";

                    long size = -1;
                    if (!isFolder && Everything_GetResultSize(i, out long s))
                        size = s;

                    DateTime? mod = null;
                    if (Everything_GetResultDateModified(i, out long ft) && ft > 0)
                    {
                        try { mod = DateTime.FromFileTime(ft); } catch { }
                    }

                    double score = ComputeRelevance(name, fullPath, qLower, isFolder, mod, userProfile, settings);

                    results.Add(new SearchItem
                    {
                        Name = name,
                        Subtitle = dir,
                        FullPath = fullPath,
                        LaunchTarget = fullPath,
                        Category = isFolder ? SearchCategory.Folder : SearchCategory.File,
                        FileSize = size,
                        DateModified = mod,
                        Score = score
                    });
                }
            }
            catch
            {
                // Everything not running or IPC busy
            }
        }

        return results
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.FullPath.Length)
            .Take(settings.MaxEverythingResults)
            .ToList();
    }

    private static double ComputeRelevance(string name, string fullPath, string qLower, bool isFolder, DateTime? mod, string userProfile, AppSettings settings)
    {
        string nameLower = name.ToLowerInvariant();
        string stemLower = Path.GetFileNameWithoutExtension(nameLower);
        double score = 0;

        bool isPrefixOrExact = nameLower == qLower || stemLower == qLower || nameLower.StartsWith(qLower);
        if (nameLower == qLower || stemLower == qLower) score += 950;
        else if (nameLower.StartsWith(qLower)) score += 620;
        else if (nameLower.Contains($" {qLower}") || nameLower.Contains($"_{qLower}") || nameLower.Contains($"-{qLower}")) score += 380;
        else if (nameLower.Contains(qLower)) score += 180;
        else score += 40;

        // De-prioritize developer/asset/config noise files (.json, .svg, .js, .dll, .inf, .xml, .ini, .log)
        string ext = isFolder ? "" : Path.GetExtension(nameLower);
        if (!isFolder && ext is ".json" or ".svg" or ".js" or ".map" or ".dll" or ".inf" or ".xml" or ".ini" or ".log")
            score -= 220;

        // Prefer shallower, cleaner paths
        int depth = fullPath.Count(c => c == '\\');
        score -= depth * 12;

        // Prefer user folders over C:\Windows / ProgramData
        if (fullPath.StartsWith(userProfile, StringComparison.OrdinalIgnoreCase)) score += 60;
        else if (fullPath.StartsWith(@"C:\Windows", StringComparison.OrdinalIgnoreCase)) score -= 120;
        else if (fullPath.StartsWith(@"C:\ProgramData", StringComparison.OrdinalIgnoreCase)) score -= 60;

        // Slight recency boost
        if (mod.HasValue)
        {
            double days = (DateTime.Now - mod.Value).TotalDays;
            if (days < 1) score += 45;
            else if (days < 7) score += 30;
            else if (days < 30) score += 15;
        }

        if (isFolder) score += 10;

        // 14-day frecency boost for files/folders/shortcuts you actually launch repeatedly:
        // - 1 launch of a .lnk/.exe shortcut promotes it to the top of Files
        // - 2+ launches of a prefix-matching .lnk/.exe shortcut (e.g. "steam.exe - Shortcut.lnk")
        //   lets it beat unused apps (1500) to become Best Match, while still losing to exact app matches (1750)!
        double usage = settings.GetDecayedUsageScore(fullPath);
        if (usage > 0)
        {
            bool isShortcutOrExe = !isFolder && ext is ".lnk" or ".exe" or ".url";
            if (isShortcutOrExe && isPrefixOrExact && usage >= 1.8)
                score += 920.0 + Math.Min(120.0, Math.Log2(usage + 1.0) * 30.0);
            else
                score += Math.Min(450.0, Math.Log2(usage + 1.0) * 220.0);
        }

        return score;
    }
}
