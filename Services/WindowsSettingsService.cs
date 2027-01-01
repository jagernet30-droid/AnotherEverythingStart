using System.IO;
using Win11SearchMenu.Models;

namespace Win11SearchMenu.Services;

public class WindowsSettingsService
{
    private readonly List<SearchItem> _entries;

    public WindowsSettingsService()
    {
        _entries = BuildCatalog();
    }

    public List<SearchItem> Search(string query, int maxResults = 8, AppSettings? settings = null)
    {
        if (string.IsNullOrWhiteSpace(query)) return new List<SearchItem>();
        var q = query.Trim().ToLowerInvariant();
        var tokens = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var hits = new List<SearchItem>();
        foreach (var item in _entries)
        {
            var nameL = item.Name.ToLowerInvariant();
            var kwL = item.Keywords.ToLowerInvariant();
            double score = 0;

            var kwWords = kwL.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (nameL == q) score = 1650;
            else if (nameL.StartsWith(q)) score = 1480;
            else if (nameL.Contains($" {q}")) score = 1380;
            else if (kwWords.Any(k => k == q)) score = 1400;
            else if (q.Length >= 3 && kwWords.Any(k => k.StartsWith(q))) score = 1300;
            else if (nameL.Contains(q)) score = 850;
            else if (kwL.Contains(q)) score = 650;
            else if (tokens.Length > 1 && tokens.All(t => nameL.Contains(t) || kwL.Contains(t))) score = 600;

            if (score > 0)
            {
                double usage = settings?.GetDecayedUsageScore(item.Name) ?? 0;
                if (usage > 0)
                    score += Math.Min(120.0, Math.Log2(usage + 1.0) * 30.0);

                hits.Add(new SearchItem
                {
                    Name = item.Name,
                    Subtitle = item.Subtitle,
                    FullPath = item.FullPath,
                    LaunchTarget = item.LaunchTarget,
                    LaunchArgs = item.LaunchArgs,
                    Category = SearchCategory.Setting,
                    Glyph = item.Glyph,
                    Keywords = item.Keywords,
                    Score = score
                });
            }
        }

        return hits.OrderByDescending(h => h.Score).Take(maxResults).ToList();
    }

    private static SearchItem S(string name, string uri, string glyph, string keywords, string subtitle = "System settings") =>
        new()
        {
            Name = name,
            Subtitle = subtitle,
            LaunchTarget = uri,
            Category = SearchCategory.Setting,
            Glyph = glyph,
            Keywords = keywords
        };

    private static SearchItem Cpl(string name, string exe, string args, string glyph, string keywords)
    {
        string sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        string fullExe = Path.IsPathRooted(exe) ? exe : Path.Combine(sys32, exe);
        return new()
        {
            Name = name,
            Subtitle = "Control panel",
            FullPath = File.Exists(fullExe) ? fullExe : "",
            LaunchTarget = exe,
            LaunchArgs = args,
            Category = SearchCategory.Setting,
            Glyph = glyph,
            Keywords = keywords
        };
    }

    private static List<SearchItem> BuildCatalog() => new()
    {
        // System
        S("Settings", "ms-settings:", "\uE713", "settings preferences options config"),
        S("Display settings", "ms-settings:display", "\uE7F4", "display monitor screen resolution refresh rate hdr scale brightness"),
        S("Night light", "ms-settings:nightlight", "\uE708", "night light blue light warm screen"),
        S("Sound settings", "ms-settings:sound", "\uE767", "sound audio volume speaker microphone output input"),
        S("Volume mixer", "ms-settings:apps-volume", "\uE9E9", "volume mixer app sound audio levels"),
        S("Notifications", "ms-settings:notifications", "\uEA8F", "notifications alerts banner do not disturb"),
        S("Power & battery", "ms-settings:powersleep", "\uE7E8", "power sleep battery screen timeout hibernate shutdown"),
        S("Storage", "ms-settings:storagesense", "\uEDA2", "storage disk space cleanup temp drives"),
        S("Multitasking", "ms-settings:multitasking", "\uE737", "multitasking snap windows alt tab virtual desktop"),
        S("Clipboard settings", "ms-settings:clipboard", "\uE77F", "clipboard history copy paste"),
        S("Remote Desktop", "ms-settings:remotedesktop", "\uE8AF", "remote desktop rdp"),
        S("About your PC", "ms-settings:about", "\uE946", "about pc specs ram cpu system info rename"),

        // Bluetooth & devices
        S("Bluetooth & devices", "ms-settings:bluetooth", "\uE702", "bluetooth devices pair headphones wireless"),
        S("Mouse settings", "ms-settings:mousetouchpad", "\uE962", "mouse pointer cursor sensitivity speed scroll wheel"),
        S("Mouse pointer & touch", "ms-settings:easeofaccess-mousepointer", "\uE962", "mouse pointer size color cursor"),
        Cpl("Mouse Properties (Classic)", "control.exe", "main.cpl", "\uE962", "mouse properties pointer acceleration enhance precision classic"),
        S("Touchpad settings", "ms-settings:devices-touchpad", "\uEFA5", "touchpad trackpad gestures"),
        S("Typing & keyboard", "ms-settings:typing", "\uE765", "keyboard typing autocorrect"),
        S("Printers & scanners", "ms-settings:printers", "\uE749", "printer scanner print"),
        S("USB settings", "ms-settings:usb", "\uE88E", "usb devices"),
        S("AutoPlay", "ms-settings:autoplay", "\uE768", "autoplay usb dvd"),

        // Network & internet
        S("Network & internet", "ms-settings:network", "\uE774", "network internet connection ethernet"),
        S("Wi-Fi settings", "ms-settings:network-wifi", "\uE701", "wifi wireless internet network"),
        S("Ethernet settings", "ms-settings:network-ethernet", "\uE839", "ethernet lan cable network"),
        S("VPN settings", "ms-settings:network-vpn", "\uE705", "vpn virtual private network"),
        S("Proxy settings", "ms-settings:network-proxy", "\uE968", "proxy network server"),
        S("Mobile hotspot", "ms-settings:network-mobilehotspot", "\uE704", "hotspot tether wifi share"),
        Cpl("Network Connections", "control.exe", "ncpa.cpl", "\uE839", "network adapters ethernet wifi dns ip classic"),

        // Personalization
        S("Personalization", "ms-settings:personalization", "\uE771", "personalization theme look customize"),
        S("Background & wallpaper", "ms-settings:personalization-background", "\uEB9F", "background wallpaper desktop picture"),
        S("Colors & dark mode", "ms-settings:colors", "\uE790", "colors dark mode light mode accent transparency"),
        S("Themes", "ms-settings:themes", "\uE771", "themes desktop icons sounds cursor"),
        S("Lock screen", "ms-settings:lockscreen", "\uEE3F", "lock screen spotlight screensaver"),
        S("Start settings", "ms-settings:personalization-start", "\uE80F", "start menu pinned recent"),
        S("Taskbar settings", "ms-settings:taskbar", "\uE75C", "taskbar alignment autohide search widgets tray icons"),
        S("Fonts", "ms-settings:fonts", "\uE8D2", "fonts typeface"),

        // Apps
        S("Installed apps", "ms-settings:appsfeatures", "\uE71D", "apps installed uninstall remove programs features"),
        S("Default apps", "ms-settings:defaultapps", "\uE74C", "default apps browser file associations"),
        S("Startup apps", "ms-settings:startupapps", "\uE7B5", "startup apps boot autostart login"),
        S("Optional features", "ms-settings:optionalfeatures", "\uE74C", "optional features windows capabilities"),

        // Accounts
        S("Accounts", "ms-settings:yourinfo", "\uE77B", "account user profile microsoft avatar"),
        S("Sign-in options", "ms-settings:signinoptions", "\uE8D7", "sign in pin password windows hello fingerprint"),

        // Time & language
        S("Date & time", "ms-settings:dateandtime", "\uE787", "date time clock timezone sync"),
        S("Language & region", "ms-settings:regionlanguage", "\uE775", "language region keyboard layout locale"),

        // Gaming
        S("Gaming & Game Mode", "ms-settings:gaming-gamemode", "\uE7FC", "gaming game mode bar captures"),
        S("Graphics settings", "ms-settings:display-advancedgraphics", "\uE7F4", "graphics gpu hardware acceleration high performance"),

        // Privacy & security
        S("Windows Security", "windowsdefender:", "\uE83D", "security defender antivirus virus firewall"),
        S("Privacy & security", "ms-settings:privacy", "\uE72E", "privacy security permissions"),
        S("Camera privacy", "ms-settings:privacy-webcam", "\uE722", "camera webcam privacy permissions"),
        S("Microphone privacy", "ms-settings:privacy-microphone", "\uE720", "microphone mic privacy permissions"),
        S("Developer settings", "ms-settings:developers", "\uEC7A", "developer mode sudo terminal"),

        // Windows Update
        S("Windows Update", "ms-settings:windowsupdate", "\uE895", "windows update check updates patch"),
        S("Recovery & reset", "ms-settings:recovery", "\uE777", "recovery reset pc advanced startup"),

        // Classic Control Panel & Admin Tools
        Cpl("Control Panel", "control.exe", "", "\uE713", "control panel classic settings"),
        Cpl("Programs and Features", "control.exe", "appwiz.cpl", "\uE71D", "programs features uninstall classic"),
        Cpl("Sound (Classic)", "control.exe", "mmsys.cpl", "\uE767", "sound playback recording classic"),
        Cpl("View advanced system settings", "SystemPropertiesAdvanced.exe", "", "\uE946", "advanced system settings page file pagefile virtual memory performance environment variables path"),
        S("Change advanced startup options", "ms-settings:recovery", "\uE777", "advanced startup recovery bios uefi safe mode"),
        S("View advanced display info", "ms-settings:display-advanced", "\uE7F4", "advanced display info refresh rate hz monitor"),
        S("Advanced keyboard settings", "ms-settings:typing", "\uE765", "advanced keyboard settings input language"),
        S("Advanced network settings", "ms-settings:network-advancedsettings", "\uE839", "advanced network settings adapter reset"),
        Cpl("Device Manager", "devmgmt.msc", "", "\uE950", "device manager drivers hardware"),
        Cpl("Disk Management", "diskmgmt.msc", "", "\uEDA2", "disk management partition format drive"),
        Cpl("Services", "services.msc", "", "\uE912", "services background daemon"),
        Cpl("Task Manager", "taskmgr.exe", "", "\uE9D9", "task manager processes cpu ram gpu performance"),
        Cpl("Registry Editor", "regedit.exe", "", "\uE74C", "registry regedit"),
        Cpl("Resource Monitor", "resmon.exe", "", "\uE9D9", "resource monitor network disk cpu"),
        Cpl("Event Viewer", "eventvwr.msc", "", "\uE7BA", "event viewer logs crash"),
        Cpl("Power Options (Classic)", "control.exe", "powercfg.cpl", "\uE7E8", "power plan high performance balanced classic"),
    };
}
