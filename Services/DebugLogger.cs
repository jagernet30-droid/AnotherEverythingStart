using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Win11SearchMenu.Services;

public static class DebugLogger
{
    public static bool Enabled { get; set; }
    private static readonly object _lock = new();
    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AnotherEverythingStart");
    public static readonly string LogPath = Path.Combine(LogDir, "debug.log");

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

    public static void Init(bool enabled = false)
    {
        Enabled = enabled;
        if (!Enabled) return;
        try
        {
            Directory.CreateDirectory(LogDir);
            if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 256 * 1024)
                File.WriteAllText(LogPath, "");
            Log("=== Session started ===");
        }
        catch { }
    }

    public static string DescribeForeground()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return "fg=NONE";
            GetWindowThreadProcessId(fg, out uint pid);
            var sb = new StringBuilder(64);
            GetClassName(fg, sb, sb.Capacity);
            string procName = "?";
            try
            {
                if (pid != 0)
                {
                    using var p = Process.GetProcessById((int)pid);
                    procName = p.ProcessName;
                }
            }
            catch { }
            return $"fg={procName}({pid})[{sb}] hwnd=0x{fg.ToInt64():X}";
        }
        catch { return "fg=ERR"; }
    }

    public static void Log(string message)
    {
        if (!Enabled) return;
        try
        {
            string line = $"{DateTime.Now:HH:mm:ss.fff} | {message}{Environment.NewLine}";
            lock (_lock)
            {
                File.AppendAllText(LogPath, line);
            }
        }
        catch { }
    }
}
