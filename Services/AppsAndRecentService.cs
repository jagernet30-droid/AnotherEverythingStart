using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Win11SearchMenu.Models;

namespace Win11SearchMenu.Services;

public class AppsAndRecentService
{
    private List<SearchItem> _apps = new();
    private readonly ConcurrentDictionary<string, ImageSource?> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfoW(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("shell32.dll", EntryPoint = "#727")]
    private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("secur32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetUserNameEx(int nameFormat, System.Text.StringBuilder userName, ref uint userNameSize);

    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
        int ReplaceIcon(int i, IntPtr hicon, ref int pi);
        int SetOverlayImage(int iImage, int iOverlay);
        int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
        int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
        int Draw(IntPtr pimldp);
        int Remove(int i);
        int GetIcon(int i, int flags, out IntPtr picon);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        string pszPath, IntPtr pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IShellItemImageFactory ppv);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx, cy; }

    private static readonly Guid IID_IShellItemImageFactory = new("bcc18b79-ba16-442f-80c4-8a59c30c463b");
    private static Guid IID_IImageList = new("46EB5926-582E-4017-9FDF-E8998DAA0950");
    private const uint SHGFI_ICON = 0x100;
    private const uint SHGFI_SYSICONINDEX = 0x4000;
    private const uint SHGFI_LARGEICON = 0x0;
    private const uint SHGFI_SMALLICON = 0x1;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x10;
    private const int SHIL_LARGE = 0x0;
    private const int SHIL_EXTRALARGE = 0x2;
    private const int ILD_TRANSPARENT = 0x1;
    private const uint FILE_ATTRIBUTE_DIRECTORY = 0x10;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x80;

    private Dictionary<string, string> _steamByName = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _steamByAppId = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _lnkByName = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<SearchItem> AllApps => _apps;

    public void RefreshApps()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<SearchItem>();

        // 1. Index ALL installed UWP / Microsoft Store & registered apps from shell:AppsFolder (e.g., WhatsApp Beta, Photos, Store)
        try
        {
            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType != null)
            {
                dynamic? shell = Activator.CreateInstance(shellType);
                dynamic? appsFolder = shell?.NameSpace("shell:AppsFolder");
                if (appsFolder != null)
                {
                    foreach (dynamic item in appsFolder.Items())
                    {
                        string name = item.Name as string ?? "";
                        string aumid = item.Path as string ?? "";
                        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(aumid)) continue;
                        if (name.Contains("Uninstall", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Readme", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Help", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Website", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (seen.Add(name))
                        {
                            string shellPath = $"shell:AppsFolder\\{aumid}";
                            list.Add(new SearchItem
                            {
                                Name = name,
                                Subtitle = "App",
                                FullPath = shellPath,
                                LaunchTarget = "explorer.exe",
                                LaunchArgs = shellPath,
                                Category = SearchCategory.App
                            });
                        }
                    }
                }
                if (shell != null) Marshal.FinalReleaseComObject(shell);
            }
        }
        catch { }

        // 2. Also scan Start Menu .lnk shortcuts for any portable/custom shortcuts not in AppsFolder
        var lnkMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] startDirs =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
        };

        foreach (var dir in startDirs)
        {
            if (!Directory.Exists(dir)) continue;
            try
            {
                foreach (var file in Directory.EnumerateFiles(dir, "*.lnk", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    lnkMap.TryAdd(name, file);
                    if (name.Contains("Uninstall", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Readme", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Help", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Website", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (seen.Add(name))
                    {
                        list.Add(new SearchItem
                        {
                            Name = name,
                            Subtitle = "App",
                            FullPath = file,
                            LaunchTarget = file,
                            Category = SearchCategory.App
                        });
                    }
                }
            }
            catch { }
        }
        _lnkByName = lnkMap;
        IndexSteamLibraries();

        // Common built-in Windows apps (UWP / inbox) so they're always searchable even without .lnk
        var inboxApps = new (string Name, string Target, string Glyph)[]
        {
            ("Microsoft Store", "ms-windows-store:", "\uE719"),
            ("Calculator", "calc.exe", "\uE8EF"),
            ("Notepad", "notepad.exe", "\uE70B"),
            ("Paint", "mspaint.exe", "\uE790"),
            ("Snipping Tool", "ms-screenclip:", "\uF407"),
            ("Photos", "ms-photos:", "\uEB9F"),
            ("File Explorer", "explorer.exe", "\uE8B7"),
            ("Command Prompt", "cmd.exe", "\uE756"),
            ("Windows Terminal", "wt.exe", "\uE756"),
            ("PowerShell", "powershell.exe", "\uE756"),
            ("Clock", "ms-clock:", "\uE823"),
        };

        foreach (var (name, target, glyph) in inboxApps)
        {
            if (seen.Add(name))
            {
                list.Add(new SearchItem
                {
                    Name = name,
                    Subtitle = "App",
                    FullPath = target,
                    LaunchTarget = target,
                    Category = SearchCategory.App,
                    Glyph = glyph
                });
            }
        }

        _apps = list.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public List<SearchItem> GetPinnedApps(AppSettings settings)
    {
        if (settings.PinnedAppNames.Count == 0)
        {
            var imported = ImportWindows11PinnedNames();
            if (imported.Count > 0)
            {
                settings.PinnedAppNames = imported;
                settings.Save();
            }
        }

        if (settings.PinnedAppNames.Count > 0)
        {
            var mapped = new List<SearchItem>();
            foreach (var name in settings.PinnedAppNames)
            {
                var found = _apps.FirstOrDefault(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (found != null) mapped.Add(CloneForUi(found));
            }
            if (mapped.Count > 0) return mapped;
        }

        // Universal Windows 11 default pinned apps (skips any not installed and fills from user's apps)
        string[] preferred =
        {
            "File Explorer", "Microsoft Edge", "Microsoft Store", "Settings",
            "Photos", "Paint", "Calculator", "Notepad",
            "Snipping Tool", "Windows Terminal", "Clock", "Word",
            "Excel", "PowerPoint", "Command Prompt", "PowerShell"
        };

        var result = new List<SearchItem>();
        foreach (var p in preferred)
        {
            var match = _apps.FirstOrDefault(a => a.Name.Equals(p, StringComparison.OrdinalIgnoreCase))
                        ?? _apps.FirstOrDefault(a => a.Name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            if (match != null && !result.Any(r => r.Name.Equals(match.Name, StringComparison.OrdinalIgnoreCase)))
                result.Add(CloneForUi(match));
            if (result.Count >= 16) break;
        }

        foreach (var app in _apps)
        {
            if (result.Count >= 16) break;
            if (!result.Any(r => r.Name.Equals(app.Name, StringComparison.OrdinalIgnoreCase)))
                result.Add(CloneForUi(app));
        }

        return result;
    }

    /// <summary>
    /// Reads the user's REAL Windows 11 Pinned Start Menu layout in exact order via built-in Export-StartLayout (no admin needed).
    /// </summary>
    private List<string> ImportWindows11PinnedNames()
    {
        var names = new List<string>();
        string tmp = Path.Combine(Path.GetTempPath(), $"aes_startlayout_{Guid.NewGuid():N}.json");
        try
        {
            var psi = new ProcessStartInfo("powershell.exe",
                $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"Export-StartLayout -Path '{tmp}'\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            proc?.WaitForExit(4500);

            if (!File.Exists(tmp)) return names;
            using var doc = JsonDocument.Parse(File.ReadAllText(tmp));
            if (!doc.RootElement.TryGetProperty("pinnedList", out var list) || list.ValueKind != JsonValueKind.Array)
                return names;

            foreach (var entry in list.EnumerateArray())
            {
                SearchItem? match = null;
                if (entry.TryGetProperty("desktopAppLink", out var lnkProp))
                {
                    string raw = Environment.ExpandEnvironmentVariables(lnkProp.GetString() ?? "");
                    string lnkName = Path.GetFileNameWithoutExtension(raw);
                    match = _apps.FirstOrDefault(a => a.FullPath.Equals(raw, StringComparison.OrdinalIgnoreCase))
                            ?? _apps.FirstOrDefault(a => a.Name.Equals(lnkName, StringComparison.OrdinalIgnoreCase));
                }
                else if (entry.TryGetProperty("packagedAppId", out var aumidProp))
                {
                    string aumid = aumidProp.GetString() ?? "";
                    if (!string.IsNullOrEmpty(aumid))
                    {
                        match = _apps.FirstOrDefault(a =>
                            a.LaunchTarget.EndsWith(aumid, StringComparison.OrdinalIgnoreCase) ||
                            a.FullPath.EndsWith(aumid, StringComparison.OrdinalIgnoreCase));

                        if (match == null)
                        {
                            string fallback = aumid switch
                            {
                                var s when s.Contains("immersivecontrolpanel", StringComparison.OrdinalIgnoreCase) => "Settings",
                                var s when s.Contains("WindowsStore", StringComparison.OrdinalIgnoreCase) => "Microsoft Store",
                                var s when s.Contains("Photos", StringComparison.OrdinalIgnoreCase) => "Photos",
                                var s when s.Contains("Paint", StringComparison.OrdinalIgnoreCase) => "Paint",
                                var s when s.Contains("Calculator", StringComparison.OrdinalIgnoreCase) => "Calculator",
                                var s when s.Contains("Notepad", StringComparison.OrdinalIgnoreCase) => "Notepad",
                                var s when s.Contains("ScreenSketch", StringComparison.OrdinalIgnoreCase) => "Snipping Tool",
                                _ => ""
                            };
                            if (!string.IsNullOrEmpty(fallback))
                                match = _apps.FirstOrDefault(a => a.Name.Equals(fallback, StringComparison.OrdinalIgnoreCase));
                        }
                    }
                }

                if (match != null && !names.Contains(match.Name, StringComparer.OrdinalIgnoreCase))
                    names.Add(match.Name);
            }
        }
        catch { }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        }
        return names;
    }

    public List<SearchItem> GetRecentFiles(int maxCount = 6)
    {
        var results = new List<SearchItem>();
        var recentDir = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
        if (!Directory.Exists(recentDir)) return results;

        try
        {
            var files = new DirectoryInfo(recentDir)
                .EnumerateFiles("*.lnk")
                .OrderByDescending(f => f.LastWriteTime)
                .Take(60);

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var fi in files)
            {
                var name = Path.GetFileNameWithoutExtension(fi.Name);
                if (string.IsNullOrWhiteSpace(name)) continue;
                // Filter out internal Windows URI/protocol stub shortcuts (ms-screenclip, ms-gamebar, etc.)
                if (name.StartsWith("ms-", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("CorrelationId=", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("--source=", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!seen.Add(name)) continue;

                results.Add(new SearchItem
                {
                    Name = name,
                    Subtitle = "",
                    FullPath = fi.FullName,
                    LaunchTarget = fi.FullName,
                    Category = SearchCategory.File,
                    DateModified = fi.LastWriteTime,
                    IsRecentEntry = true
                });
                if (results.Count >= maxCount) break;
            }
        }
        catch { }

        return results;
    }

    public List<SearchItem> GetRecentlyAddedApps(AppSettings settings, int maxCount = 3)
    {
        var results = new List<SearchItem>();
        var cutoff = DateTime.Now.AddDays(-7);
        var startDirs = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu)
        };

        var candidates = new List<(FileInfo File, string Name, DateTime Added)>();
        foreach (var dir in startDirs)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
            try
            {
                foreach (var path in Directory.EnumerateFiles(dir, "*.lnk", SearchOption.AllDirectories))
                {
                    var name = Path.GetFileNameWithoutExtension(path);
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    if (name.Contains("uninstall", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("readme", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("help", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("documentation", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (settings.HiddenRecentApps.Contains(name, StringComparer.OrdinalIgnoreCase))
                        continue;

                    var fi = new FileInfo(path);
                    var added = fi.CreationTime > fi.LastWriteTime ? fi.CreationTime : fi.LastWriteTime;
                    if (added >= cutoff)
                        candidates.Add((fi, name, added));
                }
            }
            catch { }
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in candidates.OrderByDescending(x => x.Added))
        {
            if (!seen.Add(c.Name)) continue;
            results.Add(new SearchItem
            {
                Name = c.Name,
                Subtitle = "App",
                FullPath = c.File.FullName,
                LaunchTarget = c.File.FullName,
                Category = SearchCategory.App,
                DateModified = c.Added,
                IsRecentEntry = true,
                RelativeTimeOverride = "Recently added"
            });
            if (results.Count >= maxCount) break;
        }

        return results;
    }

    public List<SearchItem> SearchApps(string query, AppSettings? settings = null, int maxResults = 6)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<SearchItem>();
        var q = query.Trim().ToLowerInvariant();
        var hits = new List<SearchItem>();

        foreach (var app in _apps)
        {
            var nl = app.Name.ToLowerInvariant();
            double score = 0;
            if (nl == q) score = 1750;
            else if (nl.StartsWith(q)) score = 1500;
            else if (nl.Contains($" {q}")) score = 1100;
            else if (nl.Contains(q) && q.Length >= 3) score = 350;

            if (score > 0)
            {
                // Capped 14-day frecency tie-breaker (+0..+120): breaks ties within the same match tier
                // without ever overriding an exact match (1750) or jumping tiers.
                double usage = settings?.GetDecayedUsageScore(app.Name) ?? 0;
                if (usage > 0)
                    score += Math.Min(120.0, Math.Log2(usage + 1.0) * 30.0);

                var c = CloneForUi(app);
                c.Score = score;
                hits.Add(c);
            }
        }

        return hits.OrderByDescending(h => h.Score).ThenBy(h => h.Name.Length).Take(maxResults).ToList();
    }

    public List<SearchItem> GetMostUsedApps(AppSettings settings)
    {
        return _apps
            .OrderByDescending(a => settings.GetDecayedUsageScore(a.Name))
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .Select(CloneForUi)
            .ToList();
    }

    public static void RecordLaunch(SearchItem item, AppSettings settings)
    {
        if (item.Category is not (SearchCategory.App or SearchCategory.Setting) || string.IsNullOrWhiteSpace(item.Name)) return;
        settings.RecordUsage(item.Name);
        settings.Save();
    }

    public ImageSource? GetIcon(string path, bool isFolder, bool large = true)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        string key = $"{(large ? "L" : "S")}|{(isFolder ? "D" : "F")}|{path}";
        if (_iconCache.TryGetValue(key, out var cached)) return cached;

        if (_iconCache.Count > 180) _iconCache.Clear();

        ImageSource? img = null;
        try
        {
            // Handle UWP / Microsoft Store apps (shell:AppsFolder\...) via IShellItemImageFactory for crisp real icons!
            if (path.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
            {
                SHCreateItemFromParsingName(path, IntPtr.Zero, IID_IShellItemImageFactory, out var factory);
                if (factory != null)
                {
                    try
                    {
                        int sz = large ? 48 : 32;
                        if (factory.GetImage(new SIZE { cx = sz, cy = sz }, 0x0, out IntPtr hbm) == 0 && hbm != IntPtr.Zero)
                        {
                            try
                            {
                                var bmp = Imaging.CreateBitmapSourceFromHBitmap(
                                    hbm, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                                bmp.Freeze();
                                img = bmp;
                            }
                            finally { DeleteObject(hbm); }
                        }
                    }
                    finally { Marshal.ReleaseComObject(factory); }
                }
                _iconCache[key] = img;
                return img;
            }

            var shfi = new SHFILEINFO();
            uint attrs = isFolder ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;
            uint flags = SHGFI_SYSICONINDEX;
            if (!File.Exists(path) && !Directory.Exists(path))
                flags |= SHGFI_USEFILEATTRIBUTES;

            IntPtr res = SHGetFileInfoW(path, attrs, ref shfi, (uint)Marshal.SizeOf(shfi), flags);
            if (res != IntPtr.Zero)
            {
                // Fetch icon directly from the system image list WITHOUT any shortcut arrow overlay!
                int shil = large ? SHIL_EXTRALARGE : SHIL_LARGE;
                if (SHGetImageList(shil, ref IID_IImageList, out var imgList) == 0 && imgList != null)
                {
                    try
                    {
                        if (imgList.GetIcon(shfi.iIcon, ILD_TRANSPARENT, out IntPtr hIcon) == 0 && hIcon != IntPtr.Zero)
                        {
                            try
                            {
                                var bmp = Imaging.CreateBitmapSourceFromHIcon(
                                    hIcon,
                                    Int32Rect.Empty,
                                    BitmapSizeOptions.FromEmptyOptions());
                                bmp.Freeze();
                                img = bmp;
                            }
                            finally
                            {
                                DestroyIcon(hIcon);
                            }
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(imgList);
                    }
                }
            }
        }
        catch { }

        _iconCache[key] = img;
        return img;
    }

    public static string GetUserDisplayName()
    {
        try
        {
            var sb = new System.Text.StringBuilder(256);
            uint size = (uint)sb.Capacity;
            if (GetUserNameEx(3, sb, ref size) && sb.Length > 0) // NameDisplay = 3
                return sb.ToString();
            var name = Environment.UserName;
            return string.IsNullOrWhiteSpace(name) ? "User" : name;
        }
        catch { return Environment.UserName; }
    }

    public static void Launch(SearchItem item, bool runAsAdmin = false)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = item.LaunchTarget,
                Arguments = item.LaunchArgs,
                UseShellExecute = true
            };
            if (runAsAdmin) psi.Verb = "runas";
            Process.Start(psi);
        }
        catch { }
    }

    public static void OpenFileLocation(SearchItem item)
    {
        if (string.IsNullOrWhiteSpace(item.FullPath)) return;
        try
        {
            if (File.Exists(item.FullPath))
                Process.Start("explorer.exe", $"/select,\"{item.FullPath}\"");
            else if (Directory.Exists(item.FullPath))
                Process.Start("explorer.exe", $"\"{item.FullPath}\"");
        }
        catch { }
    }

    private void IndexSteamLibraries()
    {
        var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var byId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            string? steamRoot = null;
            using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                steamRoot = key?.GetValue("SteamPath") as string;
            if (string.IsNullOrWhiteSpace(steamRoot) || !Directory.Exists(steamRoot))
                steamRoot = @"C:\Program Files (x86)\Steam";
            if (!Directory.Exists(steamRoot)) return;

            var libRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steamRoot };
            string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            if (File.Exists(vdf))
            {
                foreach (var line in File.ReadLines(vdf))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(line, "\"path\"\\s+\"([^\"]+)\"");
                    if (m.Success)
                    {
                        string p = m.Groups[1].Value.Replace(@"\\", @"\");
                        if (Directory.Exists(p)) libRoots.Add(p);
                    }
                }
            }

            foreach (var lib in libRoots)
            {
                string steamapps = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(steamapps)) continue;
                foreach (var acf in Directory.EnumerateFiles(steamapps, "appmanifest_*.acf"))
                {
                    try
                    {
                        string content = File.ReadAllText(acf);
                        var idM = System.Text.RegularExpressions.Regex.Match(content, "\"appid\"\\s+\"(\\d+)\"");
                        var nameM = System.Text.RegularExpressions.Regex.Match(content, "\"name\"\\s+\"([^\"]+)\"");
                        var dirM = System.Text.RegularExpressions.Regex.Match(content, "\"installdir\"\\s+\"([^\"]+)\"");
                        if (dirM.Success)
                        {
                            string gameDir = Path.Combine(steamapps, "common", dirM.Groups[1].Value);
                            if (Directory.Exists(gameDir))
                            {
                                if (idM.Success) byId.TryAdd(idM.Groups[1].Value, gameDir);
                                if (nameM.Success) byName.TryAdd(nameM.Groups[1].Value, gameDir);
                            }
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }

        _steamByName = byName;
        _steamByAppId = byId;
    }

    public bool TryResolveInstallFolder(SearchItem item, out string folderOrFile, out bool isSteamGame)
    {
        folderOrFile = "";
        isSteamGame = false;
        if (!item.IsApp) return false;

        // 1. Check Steam library by appid (from steam://rungameid/) or exact game name
        var idMatch = System.Text.RegularExpressions.Regex.Match(
            item.FullPath + " " + item.LaunchTarget + " " + item.LaunchArgs,
            @"rungameid[/\\](\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (idMatch.Success && _steamByAppId.TryGetValue(idMatch.Groups[1].Value, out var steamDirById) && Directory.Exists(steamDirById))
        {
            folderOrFile = steamDirById;
            isSteamGame = true;
            return true;
        }
        if (_steamByName.TryGetValue(item.Name, out var steamDirByName) && Directory.Exists(steamDirByName))
        {
            folderOrFile = steamDirByName;
            isSteamGame = true;
            return true;
        }

        // 2. For Win32 apps indexed via shell:AppsFolder, fall back to their Start Menu .lnk shortcut so "Open file location" works!
        if (item.FullPath.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase) &&
            _lnkByName.TryGetValue(item.Name, out var lnkPath) && File.Exists(lnkPath))
        {
            folderOrFile = lnkPath;
            return true;
        }

        return false;
    }

    private static SearchItem CloneForUi(SearchItem a) => new()
    {
        Name = a.Name,
        Subtitle = a.Subtitle,
        FullPath = a.FullPath,
        LaunchTarget = a.LaunchTarget,
        LaunchArgs = a.LaunchArgs,
        Category = a.Category,
        Glyph = a.Glyph,
        Icon = a.Icon
    };
}
