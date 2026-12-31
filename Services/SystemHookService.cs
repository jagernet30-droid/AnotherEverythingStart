using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using System.Windows.Threading;
using Microsoft.Win32;
using Win11SearchMenu.Models;

namespace Win11SearchMenu.Services;

public class SystemHookService : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WH_MOUSE_LL = 14;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;

    private const int VK_LWIN = 0x5B;
    private const int VK_RWIN = 0x5C;
    private const int VK_SHIFT = 0x10;
    private const int VK_CONTROL = 0x11;
    private const int VK_MENU = 0x12;
    private const int VK_TAB = 0x09;
    private const int VK_S = 0x53;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    private delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string? lclassName, string? windowTitle);

    private readonly AppSettings _settings;
    private readonly LowLevelProc _kbProc;
    private readonly LowLevelProc _mouseProc;
    private IntPtr _kbHook = IntPtr.Zero;
    private IntPtr _mouseHook = IntPtr.Zero;

    private bool _winDown;
    private bool _winComboUsed;
    private bool _swallowedSUp;
    public volatile bool IsPaused;
    public volatile bool IsMenuVisible;
    private DateTime _bypassUntilUtc = DateTime.MinValue;
    private Dispatcher? _uiDispatcher;

    public void BypassBriefly(int ms = 500) => _bypassUntilUtc = DateTime.UtcNow.AddMilliseconds(ms);

    // Cached taskbar Start & Search button rects across ALL monitors (primary + secondary!)
    private volatile bool _disposed;
    private volatile List<RECT> _startBtnRects = new();
    private volatile List<RECT> _searchBtnRects = new();
    private Thread? _rectPoller;

    public event Action<bool, int, int>? OnToggleRequested; // focusSearch, screenX, screenY (0,0 = primary/cursor)
    public event Action<int, int>? OnGlobalMouseDown; // screen x, y for reliable click-outside dismiss
    public event Action? OnDismissRequested; // immediate dismiss on Alt+Tab so menu never fights switcher

    public SystemHookService(AppSettings settings)
    {
        _settings = settings;
        _kbProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
    }

    public void Start()
    {
        _uiDispatcher = Dispatcher.CurrentDispatcher;
        InstallHooks();

        // Auto-heal low-level hooks after sleep/wake, lock/unlock, or display/Wallpaper Engine resets
        SystemEvents.PowerModeChanged += OnSystemWakeOrChange;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

        // Populate Start & Search button rects immediately (waits up to 400ms max) so clicks hijack on frame 1!
        var initDone = new ManualResetEventSlim(false);
        _rectPoller = new Thread(() =>
        {
            RefreshTaskbarRectsOnce();
            initDone.Set();
            PollTaskbarButtonRects();
        }) { IsBackground = true, Name = "TaskbarRectPoller" };
        _rectPoller.SetApartmentState(ApartmentState.MTA);
        _rectPoller.Start();
        initDone.Wait(400);
    }

    private void InstallHooks()
    {
        if (_disposed) return;
        _winDown = false;
        _winComboUsed = false;
        _swallowedSUp = false;
        if (_kbHook != IntPtr.Zero) { UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
        if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        IntPtr hMod = GetModuleHandle(curModule?.ModuleName);

        _kbHook = SetWindowsHookEx(WH_KEYBOARD_LL, _kbProc, hMod, 0);
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, hMod, 0);
    }

    private void ReinstallHooksOnUi()
    {
        _uiDispatcher?.BeginInvoke(DispatcherPriority.Background, () =>
        {
            if (!_disposed) InstallHooks();
        });
    }

    private void OnSystemWakeOrChange(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) ReinstallHooksOnUi();
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionUnlock || e.Reason == SessionSwitchReason.ConsoleConnect)
            ReinstallHooksOnUi();
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => ReinstallHooksOnUi();

    private void PollTaskbarButtonRects()
    {
        while (!_disposed)
        {
            Thread.Sleep(4000);
            RefreshTaskbarRectsOnce();
        }
    }

    private void RefreshTaskbarRectsOnce()
    {
        if (_disposed) return;
        try
        {
            var starts = new List<RECT>();
            var searches = new List<RECT>();

            // Enumerate primary (Shell_TrayWnd) and all secondary (Shell_SecondaryTrayWnd) taskbars via Win32 FindWindowEx
            foreach (var cls in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                IntPtr tbHwnd = IntPtr.Zero;
                while ((tbHwnd = FindWindowEx(IntPtr.Zero, tbHwnd, cls, null)) != IntPtr.Zero)
                {
                    try
                    {
                        var tb = AutomationElement.FromHandle(tbHwnd);
                        if (tb == null) continue;

                        var startEl = tb.FindFirst(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.AutomationIdProperty, "StartButton"));
                        if (startEl != null)
                        {
                            var r = startEl.Current.BoundingRectangle;
                            if (!r.IsEmpty && r.Width > 5)
                                starts.Add(new RECT { Left = (int)r.Left, Top = (int)r.Top, Right = (int)r.Right, Bottom = (int)r.Bottom });
                        }

                        var searchEl = tb.FindFirst(TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.AutomationIdProperty, "SearchButton"));
                        if (searchEl != null)
                        {
                            var r = searchEl.Current.BoundingRectangle;
                            if (!r.IsEmpty && r.Width > 5)
                                searches.Add(new RECT { Left = (int)r.Left, Top = (int)r.Top, Right = (int)r.Right, Bottom = (int)r.Bottom });
                        }
                    }
                    catch { }
                }
            }

            if (starts.Count > 0)
                _startBtnRects = starts;
            _searchBtnRects = searches;
        }
        catch { }
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !IsPaused && DateTime.UtcNow >= _bypassUntilUtc)
        {
            var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if ((kb.flags & 0x10) != 0)
                return CallNextHookEx(_kbHook, nCode, wParam, lParam);

            int msg = wParam.ToInt32();
            bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;

            // If user presses Alt+Tab while our menu is visible, hide it immediately so it never fights the switcher
            if (IsMenuVisible && isDown && kb.vkCode == VK_TAB && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0)
            {
                DebugLogger.Log($"HOOK Alt+Tab while visible -> dismiss | {DebugLogger.DescribeForeground()}");
                OnDismissRequested?.Invoke();
                return CallNextHookEx(_kbHook, nCode, wParam, lParam);
            }

            // Swallow the matching S keyup if we intercepted Win+S down
            if (_swallowedSUp && isUp && kb.vkCode == VK_S)
            {
                _swallowedSUp = false;
                return (IntPtr)1;
            }

            if (kb.vkCode == VK_LWIN || kb.vkCode == VK_RWIN)
            {
                if (isDown)
                {
                    if (!_winDown)
                    {
                        _winDown = true;
                        _winComboUsed = false;
                    }
                }
                else if (isUp)
                {
                    bool noOtherMods = (GetAsyncKeyState(VK_SHIFT) & 0x8000) == 0 &&
                                       (GetAsyncKeyState(VK_CONTROL) & 0x8000) == 0 &&
                                       (GetAsyncKeyState(VK_MENU) & 0x8000) == 0;
                    bool wasSolo = _winDown && !_winComboUsed && noOtherMods;
                    _winDown = false;
                    _winComboUsed = false;

                    if (wasSolo && _settings.InterceptWinKey)
                    {
                        // Inject unassigned dummy key 0xE8 before letting the REAL Win UP pass through!
                        // That suppresses the native Start menu while guaranteeing Windows ALWAYS receives
                        // Win UP so the Win key can NEVER get stuck down!
                        DebugLogger.Log($"HOOK WinSolo UP -> toggle | visible={IsMenuVisible} | {DebugLogger.DescribeForeground()}");
                        keybd_event(0xE8, 0, 0, UIntPtr.Zero);
                        keybd_event(0xE8, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                        OnToggleRequested?.Invoke(false, int.MinValue, int.MinValue);
                    }
                    else
                    {
                        DebugLogger.Log($"HOOK Win UP ignored (wasSolo={wasSolo}, combo={_winComboUsed}, noMods={noOtherMods}) | {DebugLogger.DescribeForeground()}");
                    }
                }
            }
            else if (_winDown && isDown)
            {
                _winComboUsed = true;
                bool noOtherMods = (GetAsyncKeyState(VK_SHIFT) & 0x8000) == 0 &&
                                   (GetAsyncKeyState(VK_CONTROL) & 0x8000) == 0 &&
                                   (GetAsyncKeyState(VK_MENU) & 0x8000) == 0;
                if (kb.vkCode == VK_S && noOtherMods && _settings.InterceptWinS)
                {
                    DebugLogger.Log($"HOOK Win+S DOWN -> toggle | visible={IsMenuVisible} | {DebugLogger.DescribeForeground()}");
                    _swallowedSUp = true;
                    keybd_event(0xE8, 0, 0, UIntPtr.Zero);
                    keybd_event(0xE8, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    OnToggleRequested?.Invoke(true, int.MinValue, int.MinValue);
                    return (IntPtr)1;
                }
            }
        }

        return CallNextHookEx(_kbHook, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && !IsPaused && DateTime.UtcNow >= _bypassUntilUtc)
        {
            int msg = wParam.ToInt32();
            if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN)
            {
                var ms = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                if (msg == WM_LBUTTONDOWN && _settings.InterceptStartButton)
                {
                    bool hitStart = _startBtnRects.Any(r => Contains(r, ms.pt));
                    bool hitSearch = _searchBtnRects.Any(r => Contains(r, ms.pt));

                    if ((hitStart || hitSearch) && IsPointOnTaskbar(ms.pt))
                    {
                        DebugLogger.Log($"HOOK Mouse {(hitSearch ? "SearchBtn" : "StartBtn")} ({ms.pt.X},{ms.pt.Y}) -> toggle | visible={IsMenuVisible}");
                        OnToggleRequested?.Invoke(hitSearch, ms.pt.X, ms.pt.Y);
                        return (IntPtr)1;
                    }
                }

                // Only notify click-outside when menu is actually visible (zero overhead while idle/gaming/AFK!)
                if (IsMenuVisible)
                    OnGlobalMouseDown?.Invoke(ms.pt.X, ms.pt.Y);
            }
        }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private static bool Contains(RECT r, POINT p) =>
        p.X >= r.Left && p.X <= r.Right && p.Y >= r.Top && p.Y <= r.Bottom;

    private static bool IsPointOnTaskbar(POINT pt)
    {
        try
        {
            IntPtr hwnd = WindowFromPoint(pt);
            if (hwnd == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(hwnd, 2); // GA_ROOT
            var sb = new StringBuilder(64);
            GetClassName(root, sb, sb.Capacity);
            var cls = sb.ToString();
            return cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd";
        }
        catch { return false; }
    }

    public void Dispose()
    {
        _disposed = true;
        SystemEvents.PowerModeChanged -= OnSystemWakeOrChange;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        if (_kbHook != IntPtr.Zero) { UnhookWindowsHookEx(_kbHook); _kbHook = IntPtr.Zero; }
        if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
    }
}
