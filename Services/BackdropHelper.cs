using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Color = System.Windows.Media.Color;

namespace Win11SearchMenu.Services;

public static class BackdropHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGINS
    {
        public int cxLeftWidth;
        public int cxRightWidth;
        public int cyTopHeight;
        public int cyBottomHeight;
    }

    private enum AccentState
    {
        ACCENT_DISABLED = 0,
        ACCENT_ENABLE_BLURBEHIND = 3,
        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    public static void HideFromAltTab(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);
    }

    public static Color GetWindowsAccentColor()
    {
        try
        {
            using var dwm = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (dwm?.GetValue("AccentColor") is int raw)
            {
                uint val = unchecked((uint)raw);
                byte r = (byte)(val & 0xFF);
                byte g = (byte)((val >> 8) & 0xFF);
                byte b = (byte)((val >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
        }
        catch { }
        return Color.FromRgb(0x00, 0x78, 0xD4); // Neutral Windows 11 blue fallback
    }

    public static bool IsLightMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("SystemUsesLightTheme") is int sysLight)
                return sysLight == 1;
            if (key?.GetValue("AppsUseLightTheme") is int appLight)
                return appLight == 1;
        }
        catch { }
        return false;
    }

    public static bool IsAccentOnStartEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("ColorPrevalence") is int cp)
                return cp == 1;
        }
        catch { }
        return true;
    }

    /// <summary>
    /// Applies Windows 11 Rounded Corners + SetWindowCompositionAttribute Acrylic Blur Behind,
    /// which NEVER drops blur on Hide()/Show(), spamming, or focus loss!
    /// </summary>
    public static (SolidColorBrush SurfaceBrush, bool IsLightUi) ApplyWin11Acrylic(Window window, bool useAccent, double opacity)
    {
        bool accentOnStart = useAccent && IsAccentOnStartEnabled();
        bool lightUi = !accentOnStart && IsLightMode();

        Color tint;
        if (accentOnStart)
        {
            var acc = GetWindowsAccentColor();
            tint = Color.FromRgb(
                (byte)Math.Clamp((int)(acc.R * 0.56 + 38), 0, 255),
                (byte)Math.Clamp((int)(acc.G * 0.56 + 26), 0, 255),
                (byte)Math.Clamp((int)(acc.B * 0.56 + 44), 0, 255));
        }
        else if (lightUi)
        {
            tint = Color.FromRgb(0xF2, 0xF2, 0xF5);
        }
        else
        {
            tint = Color.FromRgb(0x20, 0x20, 0x22);
        }

        byte alpha = lightUi
            ? (byte)Math.Clamp((int)(opacity * 235), 185, 230)
            : (byte)Math.Clamp((int)((opacity - 0.18) * 255), 145, 210);

        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd != IntPtr.Zero)
        {
            if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is HwndTarget target)
                target.BackgroundColor = Colors.Transparent;

            var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);

            int dark = lightUi ? 0 : 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));

            int corner = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            uint abgr = ((uint)alpha << 24) | ((uint)tint.B << 16) | ((uint)tint.G << 8) | tint.R;
            var accent = new AccentPolicy
            {
                AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                AccentFlags = 2,
                GradientColor = abgr
            };

            int size = Marshal.SizeOf(accent);
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, ptr, false);
                var data = new WindowCompositionAttributeData
                {
                    Attribute = 19, // WCA_ACCENT_POLICY
                    Data = ptr,
                    SizeOfData = size
                };
                SetWindowCompositionAttribute(hwnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        // Keep WPF RootBorder transparent so WCA Acrylic renders cleanly without double-tinting!
        return (new SolidColorBrush(Color.FromArgb(0x01, tint.R, tint.G, tint.B)), lightUi);
    }

    public static Color Lighten(Color c, double amount) =>
        Color.FromRgb(
            (byte)Math.Min(255, c.R + (255 - c.R) * amount),
            (byte)Math.Min(255, c.G + (255 - c.G) * amount),
            (byte)Math.Min(255, c.B + (255 - c.B) * amount));
}
