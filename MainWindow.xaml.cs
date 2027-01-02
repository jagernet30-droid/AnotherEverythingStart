using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Win11SearchMenu.Models;
using Win11SearchMenu.Services;
using Forms = System.Windows.Forms;

namespace Win11SearchMenu;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly EverythingService _everything = new();
    private readonly WindowsSettingsService _winSettings = new();
    private readonly AppsAndRecentService _apps = new();

    private readonly ObservableCollection<SearchItem> _results = new();
    private readonly DispatcherTimer _searchDebounce;
    private string _activeFilter = "All";
    private DateTime _lastHiddenUtc = DateTime.MinValue;
    private CancellationTokenSource? _searchCts;
    private SearchItem? _bestMatch;

    private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".ico", ".webp"
    };

    private static readonly HashSet<string> ScreenshotProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ScreenClippingHost", "SnippingTool", "ScreenSketch", "ShareX", "Greenshot", "Lightshot"
    };

    [DllImport("user32.dll")]
    private static extern bool LockWorkStation();
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")]
    private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SHObjectProperties(IntPtr hwnd, uint shopObjectType, string pszObjectName, string? pszPropertyPage);
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out WINRECT lpRect);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    [ComImport, Guid("602D4995-B13A-429b-A66E-1935E44F4317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList2
    {
        [PreserveSig] int HrInit();
        [PreserveSig] int AddTab(IntPtr hwnd);
        [PreserveSig] int DeleteTab(IntPtr hwnd);
        [PreserveSig] int ActivateTab(IntPtr hwnd);
        [PreserveSig] int SetActiveAlt(IntPtr hwnd);
        [PreserveSig] int MarkFullscreenWindow(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool fFullscreen);
    }

    [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090")]
    private class TaskbarListCom { }

    private ITaskbarList2? _taskbarList2;
    private IntPtr _unmarkedFullscreenHwnd = IntPtr.Zero;

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    [StructLayout(LayoutKind.Sequential)]
    private struct WINRECT { public int Left, Top, Right, Bottom; }

    private readonly Dictionary<ScrollViewer, double> _scrollTargets = new();
    private readonly Stopwatch _scrollWatch = new();
    private double _lastScrollTimeSec;
    private bool _scrollLoopActive;
    private bool _contextMenuOpen;
    private bool _isShowing;
    private bool _openedInSearchMode;
    private bool _recentExpanded;
    private List<SearchItem> _cachedPinned = new();
    private List<SearchItem> _cachedRecent = new();
    private List<SearchItem> _cachedTopApps = new();
    private List<SearchItem> _cachedHomeAll = new();
    private List<SearchItem> _cachedAllApps = new();
    private bool _homeAllIconsLoaded;
    private bool _allAppsIconsLoaded;
    private DateTime _lastRecentRefreshUtc = DateTime.MinValue;
    private readonly DispatcherTimer _idleTrimTimer;
    private UpdateInfo? _pendingUpdate;
    private DateTime _lastShownUtc = DateTime.MinValue;
    private CancellationTokenSource? _previewCts;

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;

        Width = _settings.MenuWidth;
        Height = _settings.MenuHeight;
        ResultsList.ItemsSource = _results;
        UserNameText.Text = AppsAndRecentService.GetUserDisplayName();

        _searchDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(55) };
        _searchDebounce.Tick += (_, _) =>
        {
            _searchDebounce.Stop();
            RunSearch();
        };

        _idleTrimTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _idleTrimTimer.Tick += (_, _) =>
        {
            _idleTrimTimer.Stop();
            if (!IsVisible && !_settings.PerformanceMode) TrimIdleMemory();
        };

        SourceInitialized += (_, _) =>
        {
            BackdropHelper.HideFromAltTab(this);
            ApplyVisualTheme();
        };
        RefreshAppsAndRecent();
        UpdateFilterPillStyles();
        ApplyPreviewVisibility();
        ApplyGroupingMode();
    }

    private void ApplyVisualTheme()
    {
        var (brush, isLight) = BackdropHelper.ApplyWin11Acrylic(this, _settings.UseWindowsAccentColor, _settings.AcrylicOpacity);
        RootBorder.Background = brush;
        Foreground = isLight
            ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1A, 0x1A, 0x1A))
            : System.Windows.Media.Brushes.White;
        SearchBox.Foreground = Foreground;
        SearchBox.CaretBrush = Foreground;
    }

    private void PlayOpenAnimation()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var slideAnim = new DoubleAnimation(22, 0, TimeSpan.FromMilliseconds(165)) { EasingFunction = ease };
        var fadeAnim = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(135)) { EasingFunction = ease };
        RootSlideTransform.BeginAnimation(TranslateTransform.YProperty, slideAnim);
        RootBorder.BeginAnimation(OpacityProperty, fadeAnim);
    }

    public void RefreshAppsAndRecent()
    {
        Task.Run(() =>
        {
            _apps.RefreshApps();
            var pinned = _apps.GetPinnedApps(_settings);
            var recent = BuildRecentList(24);
            var mostUsed = _apps.GetMostUsedApps(_settings);
            var homeAll = mostUsed.Take(48).ToList();
            var topApps = mostUsed.Take(10).ToList();
            var all = _apps.AllApps.ToList();

            bool perfMode = _settings.PerformanceMode;
            foreach (var p in pinned)
                if (!string.IsNullOrEmpty(p.FullPath) && !p.FullPath.EndsWith(":"))
                    p.Icon = _apps.GetIcon(p.FullPath, false, true);

            foreach (var t in topApps)
                if (!string.IsNullOrEmpty(t.FullPath) && !t.FullPath.EndsWith(":"))
                    t.Icon = _apps.GetIcon(t.FullPath, false, true);

            if (perfMode)
            {
                foreach (var m in homeAll)
                    if (m.Icon == null && !string.IsNullOrEmpty(m.FullPath) && !m.FullPath.EndsWith(":"))
                        m.Icon = _apps.GetIcon(m.FullPath, false, true);

                foreach (var a in all)
                    if (a.Icon == null && !string.IsNullOrEmpty(a.FullPath) && !a.FullPath.EndsWith(":"))
                        a.Icon = _apps.GetIcon(a.FullPath, false, false);
            }

            Dispatcher.BeginInvoke(() =>
            {
                _cachedPinned = pinned;
                _cachedRecent = recent;
                _cachedTopApps = topApps;
                _cachedHomeAll = homeAll;
                _cachedAllApps = all;
                _homeAllIconsLoaded = perfMode;
                _allAppsIconsLoaded = perfMode;
                _lastRecentRefreshUtc = DateTime.UtcNow;
                PinnedGrid.ItemsSource = pinned;
                RecentGrid.ItemsSource = _recentExpanded ? recent : recent.Take(6).ToList();
                HomeAllGrid.ItemsSource = homeAll;
                AllAppsList.ItemsSource = all;
                if (!IsVisible && !perfMode) _idleTrimTimer.Start();
            });
        });
    }

    private static void TrimIdleMemory()
    {
        try
        {
            GC.Collect(1, GCCollectionMode.Optimized, false);
            using var proc = Process.GetCurrentProcess();
            SetProcessWorkingSetSize(proc.Handle, new IntPtr(-1), new IntPtr(-1));
        }
        catch { }
    }

    private List<SearchItem> BuildRecentList(int maxTotal)
    {
        var addedApps = _apps.GetRecentlyAddedApps(_settings, 3);
        var recentFiles = _apps.GetRecentFiles(Math.Max(6, maxTotal - addedApps.Count));
        var combined = new List<SearchItem>(addedApps.Count + recentFiles.Count);
        combined.AddRange(addedApps);
        combined.AddRange(recentFiles);
        foreach (var r in combined)
            if (!string.IsNullOrEmpty(r.FullPath))
                r.Icon = _apps.GetIcon(r.FullPath, false, true);
        return combined;
    }

    private void RefreshRecentLiveAsync(bool force = false)
    {
        if (!force && !_settings.PerformanceMode && (DateTime.UtcNow - _lastRecentRefreshUtc).TotalSeconds < 30)
            return;
        _lastRecentRefreshUtc = DateTime.UtcNow;
        Task.Run(() =>
        {
            var recent = BuildRecentList(24);
            Dispatcher.BeginInvoke(() =>
            {
                _cachedRecent = recent;
                RecentGrid.ItemsSource = _recentExpanded ? recent : recent.Take(6).ToList();
            });
        });
    }

    private void RecentShowAllBtn_Click(object sender, RoutedEventArgs e)
    {
        _recentExpanded = !_recentExpanded;
        RecentGrid.ItemsSource = _recentExpanded ? _cachedRecent : _cachedRecent.Take(6).ToList();
        RecentShowAllText.Text = _recentExpanded ? "Show less" : "Show all";
        RecentShowAllChevron.Text = _recentExpanded ? "\uE70E" : "\uE76C";
    }

    public void ToggleMenu(bool focusSearch, int screenX = int.MinValue, int screenY = int.MinValue)
    {
        if (IsVisible)
        {
            // Switching between Start <-> Search while already open switches views natively instead of closing!
            if (focusSearch && !_openedInSearchMode && string.IsNullOrEmpty(SearchBox.Text))
            {
                _openedInSearchMode = true;
                PopulateSearchHome();
                ForceForegroundAndFocusSearch();
                return;
            }
            if (!focusSearch && _openedInSearchMode && string.IsNullOrEmpty(SearchBox.Text))
            {
                _openedInSearchMode = false;
                _results.Clear();
                SwitchToView(HomeView);
                ForceForegroundAndFocusSearch();
                return;
            }

            DebugLogger.Log($"ToggleMenu -> already visible, hiding");
            HideMenu("Toggle");
            return;
        }

        // Prevent double-toggle right after click-away deactivation
        double msSinceHide = (DateTime.UtcNow - _lastHiddenUtc).TotalMilliseconds;
        if (msSinceHide < 150)
        {
            DebugLogger.Log($"ToggleMenu -> BLOCKED by cooldown ({msSinceHide:F0}ms since hide)");
            return;
        }

        ShowMenu(focusSearch, screenX, screenY);
    }

    public void HandleGlobalMouseDown(int screenX, int screenY)
    {
        if (!IsVisible || PowerPopup.IsOpen || MorePopup.IsOpen || _contextMenuOpen)
            return;

        // Ignore the opening click itself
        double msSinceShow = (DateTime.UtcNow - _lastShownUtc).TotalMilliseconds;
        if (msSinceShow < 180)
        {
            DebugLogger.Log($"GlobalMouseDown ({screenX},{screenY}) -> ignored ({msSinceShow:F0}ms since show)");
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out var r))
        {
            if (screenX < r.Left || screenX > r.Right || screenY < r.Top || screenY > r.Bottom)
            {
                DebugLogger.Log($"GlobalMouseDown ({screenX},{screenY}) outside [{r.Left},{r.Top},{r.Right},{r.Bottom}] -> HideMenu");
                HideMenu("ClickOutside");
            }
        }
    }

    public void ShowMenu(bool focusSearch, int screenX = int.MinValue, int screenY = int.MinValue)
    {
        _idleTrimTimer.Stop();
        _isShowing = true;
        try
        {
            DebugLogger.Log($"ShowMenu(focusSearch={focusSearch}, xy={screenX},{screenY}) BEFORE | {DebugLogger.DescribeForeground()}");
            _lastShownUtc = DateTime.UtcNow;
            _openedInSearchMode = focusSearch;
            PositionCenteredAboveTaskbar(screenX, screenY);
            if (focusSearch && string.IsNullOrEmpty(SearchBox.Text))
                PopulateSearchHome();
            else if (!focusSearch && string.IsNullOrEmpty(SearchBox.Text))
                SwitchToView(HomeView);

            // If a fullscreen/borderless game is foreground, tell Explorer via ITaskbarList2
            // to un-hide the taskbar so BOTH taskbar and Start Menu appear together!
            RevealTaskbarOverFullscreenGame();

            // Position and show menu first, then raise Taskbar + Menu together in one clean frame
            Show();
            if (System.Windows.Application.Current is App appShow) appShow.Hooks.IsMenuVisible = true;
            // Re-apply DWM Acrylic AFTER Show() so Windows 11 never drops blur after Hide()/Show()
            ApplyVisualTheme();
            PlayOpenAnimation();
            ForceForegroundAndFocusSearch();
            RaiseTaskbarsAndMenuTogether();
            RefreshRecentLiveAsync();
            DebugLogger.Log($"ShowMenu AFTER | IsVisible={IsVisible} IsActive={IsActive} Topmost={Topmost} | {DebugLogger.DescribeForeground()}");
        }
        finally
        {
            _isShowing = false;
        }
    }

    private void EnsureTaskbarList2()
    {
        if (_taskbarList2 != null) return;
        try
        {
            var tb = (ITaskbarList2)new TaskbarListCom();
            tb.HrInit();
            _taskbarList2 = tb;
        }
        catch (Exception ex) { DebugLogger.Log($"ITaskbarList2 init EX: {ex.Message}"); }
    }

    private void RevealTaskbarOverFullscreenGame()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return;
            IntPtr root = GetAncestor(fg, 2); // GA_ROOT
            if (root != IntPtr.Zero) fg = root;

            var sb = new System.Text.StringBuilder(64);
            GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();
            if (cls is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd")
                return;

            if (!GetWindowRect(fg, out var r)) return;
            var b = Forms.Screen.FromHandle(fg).Bounds;
            bool isFs = r.Left <= b.Left && r.Top <= b.Top && r.Right >= b.Right && r.Bottom >= b.Bottom;
            if (!isFs) return;

            EnsureTaskbarList2();
            int hr = _taskbarList2?.MarkFullscreenWindow(fg, false) ?? -1;
            _unmarkedFullscreenHwnd = fg;
            DebugLogger.Log($"RevealTaskbarOverFullscreenGame: hwnd=0x{fg.ToInt64():X} [{cls}] hr=0x{hr:X}");
        }
        catch (Exception ex) { DebugLogger.Log($"RevealTaskbarOverFullscreenGame EX: {ex.Message}"); }
    }

    private void RaiseTaskbarsAndMenuTogether()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }
        catch { }
    }

    private void ForceForegroundAndFocusSearch()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            IntPtr fg = GetForegroundWindow();
            uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out _) : 0;
            uint myThread = GetCurrentThreadId();

            bool setFgOk;
            if (fgThread != 0 && fgThread != myThread)
            {
                AttachThreadInput(fgThread, myThread, true);
                setFgOk = SetForegroundWindow(hwnd);
                AttachThreadInput(fgThread, myThread, false);
            }
            else
            {
                setFgOk = SetForegroundWindow(hwnd);
            }
            DebugLogger.Log($"ForceForeground: setFgOk={setFgOk} fgThread={fgThread} myThread={myThread}");
        }
        catch (Exception ex) { DebugLogger.Log($"ForceForeground EX: {ex.Message}"); }

        Activate();
        Focus();
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);

        // Re-assert focus + taskbar/menu Z-order at Input priority so immediate typing always lands
        // and Explorer cannot push the taskbar back behind a fullscreen game after focus handoff
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (IsVisible)
            {
                Activate();
                RaiseTaskbarsAndMenuTogether();
                SearchBox.Focus();
                Keyboard.Focus(SearchBox);
            }
        });
    }

    public void HideMenu(string reason = "General")
    {
        if (!IsVisible) return;
        double openMs = (DateTime.UtcNow - _lastShownUtc).TotalMilliseconds;
        DebugLogger.Log($"HideMenu(reason={reason}) after {openMs:F0}ms | {DebugLogger.DescribeForeground()}");
        PowerPopup.IsOpen = false;
        MorePopup.IsOpen = false;
        _contextMenuOpen = false;
        _openedInSearchMode = false;
        _recentExpanded = false;
        RecentShowAllText.Text = "Show all";
        RecentShowAllChevron.Text = "\uE76C";
        RecentGrid.ItemsSource = _cachedRecent.Take(6).ToList();
        _lastHiddenUtc = DateTime.UtcNow;

        // Always reset scroll positions so it never persists across open/close
        ResetAllScrollPositions();
        HomeAllGrid.Visibility = Visibility.Collapsed;
        HomeAllChevron.Text = "\uE70D";

        Hide();
        if (System.Windows.Application.Current is App appHide) appHide.Hooks.IsMenuVisible = false;

        // Always restore the game's fullscreen flag on close so Explorer immediately tucks the taskbar
        // back behind the game whenever the game is focused (now or when Alt-Tabbing back later!)
        if (_unmarkedFullscreenHwnd != IntPtr.Zero)
        {
            IntPtr gameHwnd = _unmarkedFullscreenHwnd;
            _unmarkedFullscreenHwnd = IntPtr.Zero;
            try
            {
                int hr = _taskbarList2?.MarkFullscreenWindow(gameHwnd, true) ?? -1;
                DebugLogger.Log($"RestoreFullscreenGame: hwnd=0x{gameHwnd.ToInt64():X} hr=0x{hr:X}");
            }
            catch { }
        }

        SearchBox.Text = "";
        _activeFilter = "All";
        UpdateFilterPillStyles();
        SwitchToView(HomeView);
        _idleTrimTimer.Stop();
        if (!_settings.PerformanceMode) _idleTrimTimer.Start();
    }

    private void ResetAllScrollPositions()
    {
        _scrollTargets.Clear();
        if (_scrollLoopActive)
        {
            _scrollLoopActive = false;
            _scrollWatch.Stop();
            CompositionTarget.Rendering -= OnSmoothScrollFrame;
        }
        HomeView.ScrollToTop();
        var resScroll = FindVisualChild<ScrollViewer>(ResultsList);
        resScroll?.ScrollToTop();
    }

    private void HomeAllToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        bool expand = HomeAllGrid.Visibility != Visibility.Visible;
        HomeAllGrid.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        HomeAllChevron.Text = expand ? "\uE70E" : "\uE70D";

        if (expand && !_homeAllIconsLoaded)
        {
            _homeAllIconsLoaded = true;
            var items = _cachedHomeAll;
            Task.Run(() =>
            {
                foreach (var m in items)
                    if (m.Icon == null && !string.IsNullOrEmpty(m.FullPath) && !m.FullPath.EndsWith(":"))
                        m.Icon = _apps.GetIcon(m.FullPath, false, true);
            });
        }
    }

    public void OpenSettingsView()
    {
        if (!IsVisible) ShowMenu(false);
        LoadSettingsIntoUi();
        SwitchToView(SettingsView);
    }

    private void PositionCenteredAboveTaskbar(int screenX = int.MinValue, int screenY = int.MinValue)
    {
        Forms.Screen? screen = (screenX != int.MinValue && screenY != int.MinValue)
            ? Forms.Screen.FromPoint(new System.Drawing.Point(screenX, screenY))
            : Forms.Screen.FromPoint(Forms.Cursor.Position);
        screen ??= Forms.Screen.PrimaryScreen;
        if (screen == null) return;
        var wa = screen.WorkingArea;

        // Convert physical pixels to WPF DIPs
        var source = PresentationSource.FromVisual(this);
        double dpiX = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1.0;
        double dpiY = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1.0;

        double waLeft = wa.Left * dpiX;
        double waTop = wa.Top * dpiY;
        double waWidth = wa.Width * dpiX;
        double waBottom = wa.Bottom * dpiY;

        Left = waLeft + (waWidth - Width) / 2.0;
        Top = Math.Max(waTop + 12, waBottom - Height - 12);
    }

    private void SwitchToView(UIElement target)
    {
        HomeView.Visibility = target == HomeView ? Visibility.Visible : Visibility.Collapsed;
        AllAppsView.Visibility = target == AllAppsView ? Visibility.Visible : Visibility.Collapsed;
        SearchView.Visibility = target == SearchView ? Visibility.Visible : Visibility.Collapsed;
        SettingsView.Visibility = target == SettingsView ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        double msSinceShow = (DateTime.UtcNow - _lastShownUtc).TotalMilliseconds;
        DebugLogger.Log($"Window_Deactivated after {msSinceShow:F0}ms (isShowing={_isShowing}) | {DebugLogger.DescribeForeground()}");

        // Never auto-hide while ShowMenu() is still handing off focus or during the initial 150ms handshake
        if (_isShowing || msSinceShow < 150) return;

        // Keep open on Win+Shift+S; _keepOpen removed in public build
        if (PowerPopup.IsOpen || MorePopup.IsOpen || _contextMenuOpen) return;

        // Keep open when user presses Win+Shift+S (Snipping Tool / ScreenClippingHost)
        if (IsForegroundScreenshotTool()) return;

        HideMenu("Deactivated");
    }

    private static bool IsForegroundScreenshotTool()
    {
        try
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            GetWindowThreadProcessId(fg, out uint pid);
            if (pid == 0) return false;
            using var proc = Process.GetProcessById((int)pid);
            return ScreenshotProcesses.Contains(proc.ProcessName);
        }
        catch { return false; }
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (SettingsView.Visibility == Visibility.Visible || AllAppsView.Visibility == Visibility.Visible)
                SwitchToView(HomeView);
            else if (!string.IsNullOrEmpty(SearchBox.Text))
                SearchBox.Text = "";
            else
                HideMenu();
            e.Handled = true;
            return;
        }

        if (SearchView.Visibility == Visibility.Visible && (_bestMatch != null || _results.Count > 0))
        {
            if (e.Key == Key.Down)
            {
                if (ResultsList.SelectedIndex < 0 && _results.Count > 0)
                    ResultsList.SelectedIndex = 0;
                else if (ResultsList.SelectedIndex < _results.Count - 1)
                    ResultsList.SelectedIndex++;
                if (ResultsList.SelectedItem != null) ResultsList.ScrollIntoView(ResultsList.SelectedItem);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                if (ResultsList.SelectedIndex > 0)
                {
                    ResultsList.SelectedIndex--;
                    ResultsList.ScrollIntoView(ResultsList.SelectedItem);
                }
                else
                {
                    ResultsList.SelectedIndex = -1;
                    UpdatePreview(_bestMatch);
                }
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                var sel = (ResultsList.SelectedItem as SearchItem) ?? _bestMatch;
                if (sel != null)
                {
                    bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                    if (ctrl && sel.IsFileOrFolder)
                        AppsAndRecentService.OpenFileLocation(sel);
                    else
                    {
                        AppsAndRecentService.RecordLaunch(sel, _settings);
                        AppsAndRecentService.Launch(sel);
                    }
                    HideMenu();
                }
                e.Handled = true;
            }
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        bool hasText = !string.IsNullOrEmpty(SearchBox.Text);
        SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
        ClearSearchBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;

        if (!hasText)
        {
            _searchDebounce.Stop();
            if (_openedInSearchMode)
            {
                PopulateSearchHome();
            }
            else
            {
                _results.Clear();
                SwitchToView(HomeView);
            }
            return;
        }

        SwitchToView(SearchView);
        _searchDebounce.Stop();
        _searchDebounce.Start();
    }

    private void RunSearch()
    {
        string query = SearchBox.Text.Trim();
        if (string.IsNullOrEmpty(query)) return;

        EverythingMissingBanner.Visibility = _everything.IsEverythingRunning() ? Visibility.Collapsed : Visibility.Visible;

        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;
        string filter = _activeFilter;

        Task.Run(() =>
        {
            var combined = new List<SearchItem>();

            if (filter is "All" or "Apps")
                combined.AddRange(_apps.SearchApps(query, _settings, filter == "Apps" ? 25 : 4));

            if (filter is "All" or "Settings")
                combined.AddRange(_winSettings.Search(query, filter == "Settings" ? 25 : 4, _settings));

            if (filter is "All" or "Files" or "Folders")
                combined.AddRange(_everything.Search(query, _settings, filter));

            if (token.IsCancellationRequested) return;

            // Sort top tier: Apps/Settings/Exact File Matches by relevance, keeping Everything results cleanly below top hits
            var ordered = combined
                .OrderByDescending(i => i.Score)
                .ToList();

            // Load shell icons off the UI thread for snappy zero-stutter rendering
            foreach (var item in ordered.Take(35))
            {
                if (token.IsCancellationRequested) return;
                if (item.Icon == null && !string.IsNullOrEmpty(item.FullPath) && !item.FullPath.EndsWith(":"))
                    item.Icon = _apps.GetIcon(item.FullPath, item.Category == SearchCategory.Folder, false);
            }

            if (token.IsCancellationRequested) return;

            Dispatcher.BeginInvoke(() =>
            {
                if (token.IsCancellationRequested) return;
                _results.Clear();
                if (ordered.Count > 0)
                {
                    UpdateBestMatchCard(ordered[0]);
                    foreach (var item in ordered.Skip(1)) _results.Add(item);
                    ResultsList.SelectedIndex = -1;
                    UpdatePreview(ordered[0]);
                }
                else
                {
                    UpdateBestMatchCard(null);
                    UpdatePreview(null);
                }
                ResultCountText.Text = $"{ordered.Count} results";
            });
        }, token);
    }

    private void ResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ResultsList.SelectedItem is SearchItem sel)
        {
            BestMatchCard.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
            UpdatePreview(sel);
        }
        else if (_bestMatch != null)
        {
            BestMatchCard.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF));
            UpdatePreview(_bestMatch);
        }
    }

    private void ResultsList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var dep = e.OriginalSource as DependencyObject;
        while (dep != null && dep is not ListBoxItem)
            dep = VisualTreeHelper.GetParent(dep);
        if (dep is ListBoxItem lbi && lbi.DataContext is SearchItem sel)
        {
            AppsAndRecentService.RecordLaunch(sel, _settings);
            AppsAndRecentService.Launch(sel);
            HideMenu();
            e.Handled = true;
        }
    }

    private void ResultItem_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is ListBoxItem lbi && lbi.DataContext is SearchItem item)
            UpdatePreview(item);
    }

    private void ResultItem_RequestBringIntoView(object sender, RequestBringIntoViewEventArgs e)
    {
        // Prevent WPF ListBox from jumping scroll position by 1 item on mouse click
        if (Mouse.LeftButton == MouseButtonState.Pressed)
            e.Handled = true;
    }

    private void UpdatePreview(SearchItem? item)
    {
        if (item == null)
        {
            PreviewContent.Visibility = Visibility.Collapsed;
            return;
        }

        PreviewContent.Visibility = Visibility.Visible;
        PreviewName.Text = item.Name;

        var metaParts = new List<string> { item.CategoryLabel };
        if (!string.IsNullOrEmpty(item.FormattedSize)) metaParts.Add(item.FormattedSize);
        if (!string.IsNullOrEmpty(item.FormattedDate)) metaParts.Add(item.FormattedDate);
        PreviewMeta.Text = string.Join("  •  ", metaParts);

        bool hasPath = !string.IsNullOrWhiteSpace(item.FullPath) && !item.FullPath.EndsWith(":");
        PreviewPathLabel.Visibility = hasPath ? Visibility.Visible : Visibility.Collapsed;
        PreviewPath.Visibility = hasPath ? Visibility.Visible : Visibility.Collapsed;
        PreviewPath.Text = item.FullPath;

        ActionOpenLocBtn.Visibility = item.IsFileOrFolder ? Visibility.Visible : Visibility.Collapsed;
        ActionCopyPathBtn.Visibility = hasPath ? Visibility.Visible : Visibility.Collapsed;
        ActionRunAdminBtn.Visibility = item.CanRunAsAdmin ? Visibility.Visible : Visibility.Collapsed;

        // Thumbnail preview for images, otherwise crisp large shell icon or Fluent glyph
        PreviewThumbnail.Visibility = Visibility.Collapsed;
        PreviewIcon.Visibility = Visibility.Collapsed;
        PreviewGlyph.Visibility = Visibility.Collapsed;

        if (item.Category == SearchCategory.File && File.Exists(item.FullPath) &&
            ImageExts.Contains(Path.GetExtension(item.FullPath)))
        {
            // Decode image thumbnail asynchronously off the UI thread so scrolling/hovering never lags!
            _previewCts?.Cancel();
            _previewCts = new CancellationTokenSource();
            var token = _previewCts.Token;
            string imgPath = item.FullPath;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(40, token);
                    if (token.IsCancellationRequested) return;
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 180;
                    bmp.UriSource = new Uri(imgPath);
                    bmp.EndInit();
                    bmp.Freeze();
                    if (!token.IsCancellationRequested)
                    {
                        Dispatcher.BeginInvoke(() =>
                        {
                            if (!token.IsCancellationRequested)
                            {
                                PreviewThumbnail.Source = bmp;
                                PreviewThumbnail.Visibility = Visibility.Visible;
                                PreviewIcon.Visibility = Visibility.Collapsed;
                            }
                        });
                    }
                }
                catch { }
            }, token);
            return;
        }

        var largeIcon = hasPath ? _apps.GetIcon(item.FullPath, item.Category == SearchCategory.Folder, true) : item.Icon;
        if (largeIcon != null)
        {
            PreviewIcon.Source = largeIcon;
            PreviewIcon.Visibility = Visibility.Visible;
        }
        else if (!string.IsNullOrEmpty(item.Glyph))
        {
            PreviewGlyph.Text = item.Glyph;
            PreviewGlyph.Visibility = Visibility.Visible;
        }
    }

    private void PopulateSearchHome()
    {
        _searchCts?.Cancel();
        _bestMatch = null;
        BestMatchSection.Visibility = Visibility.Collapsed;
        EverythingMissingBanner.Visibility = _everything.IsEverythingRunning() ? Visibility.Collapsed : Visibility.Visible;

        _results.Clear();
        if (_activeFilter is "All" or "Apps")
        {
            foreach (var a in _cachedTopApps.Take(8))
                _results.Add(a);
        }
        if (_activeFilter is "All" or "Files" or "Folders")
        {
            foreach (var r in _cachedRecent)
            {
                if (_activeFilter == "Files" && r.Category != SearchCategory.File) continue;
                if (_activeFilter == "Folders" && r.Category != SearchCategory.Folder) continue;
                _results.Add(r);
            }
        }
        if (_activeFilter == "Settings")
        {
            foreach (var s in _winSettings.Search("settings", 10))
                _results.Add(s);
        }

        ResultCountText.Text = "";
        ResultsList.SelectedIndex = -1;
        UpdatePreview(_results.FirstOrDefault());
        SwitchToView(SearchView);
    }

    private void FilterBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string mode)
        {
            _activeFilter = mode;
            UpdateFilterPillStyles();
            if (string.IsNullOrWhiteSpace(SearchBox.Text) && _openedInSearchMode)
                PopulateSearchHome();
            else
                RunSearch();
        }
    }

    private void UpdateFilterPillStyles()
    {
        var accentBrush = new SolidColorBrush(BackdropHelper.Lighten(BackdropHelper.GetWindowsAccentColor(), 0.35));
        var normalBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));

        foreach (var btn in new[] { FilterAll, FilterApps, FilterSettings, FilterFiles, FilterFolders })
        {
            bool active = (btn.Tag as string) == _activeFilter;
            btn.Background = active ? accentBrush : normalBrush;
        }
    }

    private void GroupToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.GroupSearchResults = !_settings.GroupSearchResults;
        _settings.Save();
        ApplyGroupingMode();
    }

    private void ApplyGroupingMode()
    {
        var view = CollectionViewSource.GetDefaultView(_results);
        view.GroupDescriptions.Clear();
        if (_settings.GroupSearchResults)
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(SearchItem.GroupHeader)));

        GroupToggleBtn.Content = _settings.GroupSearchResults ? "Grouped" : "Flat";
        MoreResultsLabel.Visibility = _settings.GroupSearchResults ? Visibility.Collapsed : Visibility.Visible;
        var accent = new SolidColorBrush(BackdropHelper.Lighten(BackdropHelper.GetWindowsAccentColor(), 0.35));
        var normal = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF));
        GroupToggleBtn.Background = _settings.GroupSearchResults ? accent : normal;
    }

    private void TogglePreviewBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.ShowPreviewPane = !_settings.ShowPreviewPane;
        _settings.Save();
        ApplyPreviewVisibility();
    }

    private void ApplyPreviewVisibility()
    {
        PreviewPane.Visibility = _settings.ShowPreviewPane ? Visibility.Visible : Visibility.Collapsed;
        PreviewCol.Width = _settings.ShowPreviewPane ? new GridLength(_settings.PreviewWidth) : new GridLength(0);
    }

    private void ClearSearchBtn_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        SearchBox.Focus();
    }

    private void PinnedItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is SearchItem item)
        {
            AppsAndRecentService.RecordLaunch(item, _settings);
            AppsAndRecentService.Launch(item);
            HideMenu();
        }
    }

    private void AllAppsBtn_Click(object sender, RoutedEventArgs e)
    {
        SwitchToView(AllAppsView);
        if (!_allAppsIconsLoaded)
        {
            _allAppsIconsLoaded = true;
            var items = _cachedAllApps;
            Task.Run(() =>
            {
                foreach (var a in items)
                    if (a.Icon == null && !string.IsNullOrEmpty(a.FullPath) && !a.FullPath.EndsWith(":"))
                        a.Icon = _apps.GetIcon(a.FullPath, false, false);
            });
        }
    }
    private void BackToHomeBtn_Click(object sender, RoutedEventArgs e) => SwitchToView(HomeView);

    private void AllAppsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (AllAppsList.SelectedItem is SearchItem item)
        {
            AppsAndRecentService.Launch(item);
            HideMenu();
        }
    }

    private SearchItem? CurrentSelectedItem => (ResultsList.SelectedItem as SearchItem) ?? _bestMatch;

    private void ActionOpen_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentSelectedItem is SearchItem sel) { AppsAndRecentService.Launch(sel); HideMenu(); }
    }

    private void ActionOpenLocation_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentSelectedItem is SearchItem sel) { AppsAndRecentService.OpenFileLocation(sel); HideMenu(); }
    }

    private void ActionCopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentSelectedItem is SearchItem sel && !string.IsNullOrEmpty(sel.FullPath))
            System.Windows.Clipboard.SetText(sel.FullPath);
    }

    private void ActionRunAdmin_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentSelectedItem is SearchItem sel) { AppsAndRecentService.Launch(sel, true); HideMenu(); }
    }

    private void UpdateBestMatchCard(SearchItem? item)
    {
        _bestMatch = item;
        if (item == null)
        {
            BestMatchSection.Visibility = Visibility.Collapsed;
            return;
        }

        BestMatchSection.Visibility = Visibility.Visible;
        BestMatchName.Text = item.Name;
        BestMatchSub.Text = string.IsNullOrWhiteSpace(item.Subtitle) ? item.CategoryLabel : item.Subtitle;
        BestMatchBadge.Text = item.CategoryLabel;

        bool hasPath = !string.IsNullOrWhiteSpace(item.FullPath) && !item.FullPath.EndsWith(":");
        var icon = hasPath ? _apps.GetIcon(item.FullPath, item.Category == SearchCategory.Folder, true) : item.Icon;
        if (icon != null)
        {
            BestMatchIcon.Source = icon;
            BestMatchIcon.Visibility = Visibility.Visible;
            BestMatchGlyph.Visibility = Visibility.Collapsed;
        }
        else
        {
            BestMatchIcon.Visibility = Visibility.Collapsed;
            BestMatchGlyph.Text = string.IsNullOrEmpty(item.Glyph) ? "\uE721" : item.Glyph;
            BestMatchGlyph.Visibility = Visibility.Visible;
        }
    }

    private void BestMatchCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_bestMatch == null) return;
        AppsAndRecentService.RecordLaunch(_bestMatch, _settings);
        AppsAndRecentService.Launch(_bestMatch);
        HideMenu();
    }

    private void BestMatchCard_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_bestMatch == null) return;
        ShowItemContextMenu(BestMatchCard, _bestMatch);
        e.Handled = true;
    }

    private void MoreMenuBtn_Click(object sender, RoutedEventArgs e) => MorePopup.IsOpen = !MorePopup.IsOpen;

    private void OpenWindowsSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true });
        HideMenu();
    }

    private void RestoreWindowsStartBtn_Click(object sender, RoutedEventArgs e)
    {
        MorePopup.IsOpen = false;
        if (System.Windows.Application.Current is App app)
            app.SetPaused(true);
        else
            HideMenu();
    }

    public void ShowUpdateAvailable(UpdateInfo info, bool ignoreDismissed = false)
    {
        if (!ignoreDismissed &&
            !string.IsNullOrEmpty(_settings.DismissedUpdateTag) &&
            _settings.DismissedUpdateTag.Equals(info.TagName, StringComparison.OrdinalIgnoreCase))
            return;

        _pendingUpdate = info;
        UpdateBannerText.Text = $"Update available: v{info.LatestVersion}";
        UpdateNotesText.Text = info.ReleaseNotes;
        UpdateNotesText.Visibility = Visibility.Collapsed;
        UpdateNotesToggleBtn.Content = "What's new";
        UpdateNotesToggleBtn.Visibility = Visibility.Visible;
        UpdateNowBtn.Content = "Update now";
        UpdateNowBtn.IsEnabled = true;
        UpdateNowBtn.Visibility = Visibility.Visible;
        UpdateBanner.Visibility = Visibility.Visible;
    }

    private void UpdateNotesToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        bool show = UpdateNotesText.Visibility != Visibility.Visible;
        UpdateNotesText.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        UpdateNotesToggleBtn.Content = show ? "Hide notes" : "What's new";
    }

    private async void CheckForUpdatesBtn_Click(object sender, RoutedEventArgs e)
    {
        MorePopup.IsOpen = false;
        await CheckForUpdatesInteractiveAsync();
    }

    public async Task CheckForUpdatesInteractiveAsync()
    {
        UpdateBannerText.Text = $"Checking for updates... (v{UpdateCheckService.CurrentVersion})";
        UpdateNowBtn.Visibility = Visibility.Collapsed;
        UpdateNotesToggleBtn.Visibility = Visibility.Collapsed;
        UpdateNotesText.Visibility = Visibility.Collapsed;
        UpdateBanner.Visibility = Visibility.Visible;

        var info = await UpdateCheckService.CheckForUpdateAsync();
        if (info != null)
        {
            ShowUpdateAvailable(info, ignoreDismissed: true);
        }
        else
        {
            UpdateBannerText.Text = $"You're up to date (v{UpdateCheckService.CurrentVersion})";
        }
    }

    private async void UpdateNowBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdate == null) return;
        UpdateNowBtn.IsEnabled = false;
        UpdateNowBtn.Content = "Downloading...";
        await UpdateCheckService.DownloadAndLaunchInstallerAsync(_pendingUpdate);
        HideMenu();
    }

    private void DismissUpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_pendingUpdate != null && !string.IsNullOrEmpty(_pendingUpdate.TagName))
        {
            _settings.DismissedUpdateTag = _pendingUpdate.TagName;
            _settings.Save();
        }
        UpdateBanner.Visibility = Visibility.Collapsed;
    }

    private void InstallEverythingBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe",
                "/c winget install --id voidtools.Everything --exact --accept-package-agreements --accept-source-agreements && if exist \"%ProgramFiles%\\Everything\\Everything.exe\" start \"\" \"%ProgramFiles%\\Everything\\Everything.exe\" -startup")
            {
                UseShellExecute = true
            });
            HideMenu();
        }
        catch { }
    }

    private void FooterSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        MorePopup.IsOpen = false;
        if (SettingsView.Visibility == Visibility.Visible)
            SwitchToView(HomeView);
        else
            OpenSettingsView();
    }

    // Frame-rate-independent smooth scroll (works identically on 60Hz, 144Hz, 240Hz — never snappy, never slow)
    private void SmoothScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        ScrollViewer? sv = sender as ScrollViewer ?? FindVisualChild<ScrollViewer>(sender as DependencyObject);
        if (sv == null || sv.ScrollableHeight <= 0) return;

        e.Handled = true;
        double currentTarget = _scrollTargets.TryGetValue(sv, out double t) ? t : sv.VerticalOffset;
        double newTarget = Math.Clamp(currentTarget - e.Delta * 0.65, 0, sv.ScrollableHeight);
        _scrollTargets[sv] = newTarget;

        if (!_scrollLoopActive)
        {
            _scrollLoopActive = true;
            _scrollWatch.Restart();
            _lastScrollTimeSec = 0;
            CompositionTarget.Rendering += OnSmoothScrollFrame;
        }
    }

    private void OnSmoothScrollFrame(object? sender, EventArgs e)
    {
        double now = _scrollWatch.Elapsed.TotalSeconds;
        double dt = Math.Clamp(now - _lastScrollTimeSec, 0.001, 0.05);
        _lastScrollTimeSec = now;

        // Smooth ~150ms exponential decay independent of monitor refresh rate
        double factor = 1.0 - Math.Exp(-14.0 * dt);

        bool anyActive = false;
        var keys = _scrollTargets.Keys.ToList();
        foreach (var sv in keys)
        {
            double target = Math.Clamp(_scrollTargets[sv], 0, sv.ScrollableHeight);
            double cur = sv.VerticalOffset;
            double diff = target - cur;

            if (Math.Abs(diff) < 0.5)
            {
                sv.ScrollToVerticalOffset(target);
                _scrollTargets.Remove(sv);
            }
            else
            {
                sv.ScrollToVerticalOffset(cur + diff * factor);
                anyActive = true;
            }
        }

        if (!anyActive)
        {
            _scrollLoopActive = false;
            _scrollWatch.Stop();
            CompositionTarget.Rendering -= OnSmoothScrollFrame;
        }
    }

    private static T? FindVisualChild<T>(DependencyObject? obj) where T : DependencyObject
    {
        if (obj == null) return null;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(obj); i++)
        {
            var child = VisualTreeHelper.GetChild(obj, i);
            if (child is T match) return match;
            var nested = FindVisualChild<T>(child);
            if (nested != null) return nested;
        }
        return null;
    }

    // Sleek dark Windows 11 Right-Click Context Menu
    private void Item_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is SearchItem item)
        {
            ShowItemContextMenu(fe, item);
            e.Handled = true;
        }
    }

    private void ResultsList_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var dep = e.OriginalSource as DependencyObject;
        while (dep != null && dep is not ListBoxItem)
            dep = VisualTreeHelper.GetParent(dep);
        if (dep is ListBoxItem lbi && lbi.DataContext is SearchItem item)
        {
            ResultsList.SelectedItem = item;
            ShowItemContextMenu(lbi, item);
            e.Handled = true;
        }
    }

    private void ShowItemContextMenu(FrameworkElement target, SearchItem item)
    {
        var cm = new ContextMenu();
        cm.Closed += (_, _) =>
        {
            _contextMenuOpen = false;
            // If user dismissed the context menu by clicking OUTSIDE our Start Menu window,
            // another window is now foreground — hide the Start Menu immediately instead of getting stuck!
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                if (!IsVisible || _contextMenuOpen || PowerPopup.IsOpen || MorePopup.IsOpen) return;
                var myHwnd = new WindowInteropHelper(this).Handle;
                var fg = GetForegroundWindow();
                if (myHwnd != IntPtr.Zero && fg != myHwnd && !IsForegroundScreenshotTool())
                    HideMenu("ContextMenuClickOutside");
            });
        };

        cm.Items.Add(MakeMenuItem("Open", "\uE8A7", () =>
        {
            AppsAndRecentService.RecordLaunch(item, _settings);
            AppsAndRecentService.Launch(item);
            HideMenu();
        }));

        if (item.CanRunAsAdmin)
        {
            cm.Items.Add(MakeMenuItem("Run as administrator", "\uE7EF", () =>
            {
                AppsAndRecentService.RecordLaunch(item, _settings);
                AppsAndRecentService.Launch(item, true);
                HideMenu();
            }));
        }

        if (_apps.TryResolveInstallFolder(item, out string resolvedPath, out bool isSteamGame))
        {
            cm.Items.Add(MakeMenuItem(isSteamGame ? "Open game folder" : "Open file location", "\uE8B7", () =>
            {
                try
                {
                    if (Directory.Exists(resolvedPath))
                        Process.Start("explorer.exe", $"\"{resolvedPath}\"");
                    else if (File.Exists(resolvedPath))
                        Process.Start("explorer.exe", $"/select,\"{resolvedPath}\"");
                }
                catch { }
                HideMenu();
            }));
        }
        else if (item.IsFileOrFolder || (!string.IsNullOrWhiteSpace(item.FullPath) && File.Exists(item.FullPath)))
        {
            cm.Items.Add(MakeMenuItem("Open file location", "\uE8B7", () =>
            {
                AppsAndRecentService.OpenFileLocation(item);
                HideMenu();
            }));
        }

        if (item.IsApp)
        {
            var currentPins = _settings.PinnedAppNames.Count > 0
                ? _settings.PinnedAppNames
                : _cachedPinned.Select(p => p.Name).ToList();
            int pinIdx = currentPins.FindIndex(n => n.Equals(item.Name, StringComparison.OrdinalIgnoreCase));
            bool isPinned = pinIdx >= 0;

            if (isPinned)
            {
                if (pinIdx > 0)
                {
                    cm.Items.Add(MakeMenuItem("Move to front", "\uE74A", () => MovePinnedApp(item.Name, 0)));
                    cm.Items.Add(MakeMenuItem("Move left", "\uE72B", () => MovePinnedApp(item.Name, pinIdx - 1)));
                }
                if (pinIdx < currentPins.Count - 1)
                {
                    cm.Items.Add(MakeMenuItem("Move right", "\uE72A", () => MovePinnedApp(item.Name, pinIdx + 1)));
                }
            }

            cm.Items.Add(MakeMenuItem(isPinned ? "Unpin from Start" : "Pin to Start", "\uE718", () =>
            {
                if (_settings.PinnedAppNames.Count == 0)
                    _settings.PinnedAppNames = _cachedPinned.Select(p => p.Name).ToList();
                if (isPinned)
                    _settings.PinnedAppNames.RemoveAll(n => n.Equals(item.Name, StringComparison.OrdinalIgnoreCase));
                else if (!_settings.PinnedAppNames.Contains(item.Name, StringComparer.OrdinalIgnoreCase))
                    _settings.PinnedAppNames.Add(item.Name);
                _settings.Save();
                RefreshAppsAndRecent();
            }));

            cm.Items.Add(MakeMenuItem("Uninstall", "\uE74D", () =>
            {
                Process.Start(new ProcessStartInfo("ms-settings:appsfeatures") { UseShellExecute = true });
                HideMenu();
            }));
        }

        if (item.IsRecentEntry)
        {
            cm.Items.Add(MakeMenuItem("Remove from list", "\uE711", () =>
            {
                if (item.RelativeTimeOverride == "Recently added")
                {
                    if (!_settings.HiddenRecentApps.Contains(item.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        _settings.HiddenRecentApps.Add(item.Name);
                        _settings.Save();
                    }
                }
                else if (!string.IsNullOrWhiteSpace(item.FullPath) && File.Exists(item.FullPath))
                {
                    try { File.Delete(item.FullPath); } catch { }
                }
                RefreshRecentLiveAsync(force: true);
            }));
        }

        if (!string.IsNullOrWhiteSpace(item.FullPath) && !item.FullPath.EndsWith(":"))
        {
            cm.Items.Add(MakeMenuItem("Copy full path", "\uE8C8", () =>
            {
                System.Windows.Clipboard.SetText(item.FullPath);
            }));

            if (File.Exists(item.FullPath) || Directory.Exists(item.FullPath))
            {
                cm.Items.Add(MakeMenuItem("Properties", "\uE946", () =>
                {
                    var hwnd = new WindowInteropHelper(this).Handle;
                    SHObjectProperties(hwnd, 0x00000002, item.FullPath, null); // SHOP_FILEPATH
                    HideMenu();
                }));
            }
        }

        _contextMenuOpen = true;
        cm.PlacementTarget = target;
        cm.IsOpen = true;
    }

    private void MovePinnedApp(string appName, int newIndex)
    {
        if (_settings.PinnedAppNames.Count == 0)
            _settings.PinnedAppNames = _cachedPinned.Select(p => p.Name).ToList();
        int idx = _settings.PinnedAppNames.FindIndex(n => n.Equals(appName, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return;
        string item = _settings.PinnedAppNames[idx];
        _settings.PinnedAppNames.RemoveAt(idx);
        newIndex = Math.Clamp(newIndex, 0, _settings.PinnedAppNames.Count);
        _settings.PinnedAppNames.Insert(newIndex, item);
        _settings.Save();
        RefreshAppsAndRecent();
    }

    private MenuItem MakeMenuItem(string header, string glyph, Action onClick)
    {
        var mi = new MenuItem
        {
            Header = header,
            Icon = new TextBlock
            {
                Text = glyph,
                FontFamily = (System.Windows.Media.FontFamily)FindResource("IconFont"),
                FontSize = 13,
                Foreground = System.Windows.Media.Brushes.White
            }
        };
        mi.Click += (_, _) => onClick();
        return mi;
    }

    private void LoadSettingsIntoUi()
    {
        ChkWinKey.IsChecked = _settings.InterceptWinKey;
        ChkWinS.IsChecked = _settings.InterceptWinS;
        ChkStartBtn.IsChecked = _settings.InterceptStartButton;
        ChkAccent.IsChecked = _settings.UseWindowsAccentColor;
        ChkPerformanceMode.IsChecked = _settings.PerformanceMode;
        TxtExclusions.Text = string.Join(Environment.NewLine, _settings.ExcludedPaths);

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Search");
            ChkHideTaskbarSearch.IsChecked = (key?.GetValue("SearchboxTaskbarMode") as int? ?? 2) == 0;
            using var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            ChkAutostart.IsChecked = HasAutostartTask() || runKey?.GetValue("AnotherEverythingStart") != null;
        }
        catch { }
    }

    private static bool HasAutostartTask()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("schtasks.exe", "/Query /TN \"AnotherEverythingStart\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            p?.WaitForExit(1500);
            return p?.ExitCode == 0;
        }
        catch { return false; }
    }

    private void SaveSettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.InterceptWinKey = ChkWinKey.IsChecked == true;
        _settings.InterceptWinS = ChkWinS.IsChecked == true;
        bool prevPerf = _settings.PerformanceMode;
        _settings.InterceptStartButton = ChkStartBtn.IsChecked == true;
        _settings.UseWindowsAccentColor = ChkAccent.IsChecked == true;
        _settings.PerformanceMode = ChkPerformanceMode.IsChecked == true;
        if (_settings.PerformanceMode) _idleTrimTimer.Stop();
        if (prevPerf != _settings.PerformanceMode) RefreshAppsAndRecent();
        _settings.ExcludedPaths = TxtExclusions.Text
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList();
        _settings.Save();

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Search");
            key.SetValue("SearchboxTaskbarMode", ChkHideTaskbarSearch.IsChecked == true ? 0 : 2, RegistryValueKind.DWord);
            using var runKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            // Remove legacy slower HKCU\Run entry; use High-Priority Logon Scheduled Task (bypasses Win11 10s startup delay)
            runKey.DeleteValue("AnotherEverythingStart", false);
            if (ChkAutostart.IsChecked == true)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath))
                {
                    string safeExe = exePath.Replace("'", "''");
                    string ps = $"$a = New-ScheduledTaskAction -Execute '{safeExe}' -Argument '--startup'; " +
                                "$t = New-ScheduledTaskTrigger -AtLogOn -User ($env:USERDOMAIN + '\\' + $env:USERNAME); " +
                                "$s = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Seconds 0) -Priority 4; " +
                                "Register-ScheduledTask -TaskName 'AnotherEverythingStart' -Action $a -Trigger $t -Settings $s -Force";
                    Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"{ps}\"")
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });
                }
            }
            else
            {
                Process.Start(new ProcessStartInfo("schtasks.exe", "/Delete /F /TN \"AnotherEverythingStart\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
        }
        catch { }

        ApplyVisualTheme();
        SwitchToView(HomeView);
    }

    private void CloseSettingsBtn_Click(object sender, RoutedEventArgs e) => SwitchToView(HomeView);

    private void OpenWinTaskbarSettings_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("ms-settings:taskbar") { UseShellExecute = true });
        HideMenu();
    }

    private void PowerBtn_Click(object sender, RoutedEventArgs e) => PowerPopup.IsOpen = !PowerPopup.IsOpen;
    private void PowerLock_Click(object sender, RoutedEventArgs e) { PowerPopup.IsOpen = false; HideMenu(); LockWorkStation(); }
    private void PowerSleep_Click(object sender, RoutedEventArgs e) { PowerPopup.IsOpen = false; HideMenu(); Forms.Application.SetSuspendState(Forms.PowerState.Suspend, false, false); }
    private void PowerRestart_Click(object sender, RoutedEventArgs e) { PowerPopup.IsOpen = false; HideMenu(); Process.Start("shutdown", "/r /t 0"); }
    private void PowerShutdown_Click(object sender, RoutedEventArgs e) { PowerPopup.IsOpen = false; HideMenu(); Process.Start("shutdown", "/s /t 0"); }
}
