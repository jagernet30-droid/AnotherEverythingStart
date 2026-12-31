using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace Win11SearchMenu.Models;

public enum SearchCategory
{
    App,
    Setting,
    Folder,
    File
}

public class SearchItem : INotifyPropertyChanged
{
    public string Name { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string FullPath { get; set; } = "";
    public string LaunchTarget { get; set; } = "";
    public string LaunchArgs { get; set; } = "";
    public SearchCategory Category { get; set; }
    public double Score { get; set; }
    public long FileSize { get; set; } = -1;
    public DateTime? DateModified { get; set; }
    public string Glyph { get; set; } = "";
    public string Keywords { get; set; } = "";
    public bool IsRecentEntry { get; set; }
    public string? RelativeTimeOverride { get; set; }

    private ImageSource? _icon;
    public ImageSource? Icon
    {
        get => _icon;
        set { _icon = value; OnPropertyChanged(); }
    }

    public bool IsFileOrFolder => Category is SearchCategory.File or SearchCategory.Folder;
    public bool IsApp => Category == SearchCategory.App;
    public bool IsSetting => Category == SearchCategory.Setting;
    public bool CanRunAsAdmin => Category == SearchCategory.App ||
        (Category == SearchCategory.File && (FullPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                                             FullPath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ||
                                             FullPath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) ||
                                             FullPath.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)));

    public string GroupHeader => Category switch
    {
        SearchCategory.Setting => "Settings",
        SearchCategory.App => "Apps",
        SearchCategory.Folder => "Folders",
        SearchCategory.File => "Files",
        _ => "Other"
    };

    public string CategoryLabel => Category switch
    {
        SearchCategory.App => "App",
        SearchCategory.Setting => "System settings",
        SearchCategory.Folder => "File folder",
        SearchCategory.File => GetExtensionLabel(),
        _ => ""
    };

    public string FormattedSize
    {
        get
        {
            if (FileSize < 0) return "";
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double val = FileSize;
            int idx = 0;
            while (val >= 1024 && idx < units.Length - 1) { val /= 1024; idx++; }
            return idx == 0 ? $"{val:0} B" : $"{val:0.#} {units[idx]}";
        }
    }

    public string FormattedDate => DateModified.HasValue ? DateModified.Value.ToString("g") : "";

    public string RelativeTime
    {
        get
        {
            if (!string.IsNullOrEmpty(RelativeTimeOverride)) return RelativeTimeOverride;
            if (!DateModified.HasValue) return "";
            var diff = DateTime.Now - DateModified.Value;
            if (diff.TotalMinutes < 1) return "Just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
            if (diff.TotalDays < 2) return $"Yesterday at {DateModified.Value:t}";
            return DateModified.Value.ToString("MMM d");
        }
    }

    private string GetExtensionLabel()
    {
        var ext = System.IO.Path.GetExtension(FullPath);
        if (string.IsNullOrEmpty(ext)) return "File";
        return $"{ext.TrimStart('.').ToUpperInvariant()} File";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
