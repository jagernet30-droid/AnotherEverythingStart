using System.Drawing;
using System.Threading;
using System.Windows;
using Win11SearchMenu.Models;
using Win11SearchMenu.Services;
using Forms = System.Windows.Forms;

namespace Win11SearchMenu;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private AppSettings _settings = null!;
    private SystemHookService _hooks = null!;
    private MainWindow _mainWindow = null!;
    private Forms.NotifyIcon _trayIcon = null!;

    public SystemHookService Hooks => _hooks;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Safety fallback: if anything crashes unexpectedly, immediately release hooks so Windows Search takes over
        AppDomain.CurrentDomain.UnhandledException += (_, _) => _hooks?.Dispose();
        DispatcherUnhandledException += (_, args) =>
        {
            _hooks?.Dispose();
            args.Handled = false;
        };

        _singleInstanceMutex = new Mutex(true, "AnotherEverythingStart_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        _settings = AppSettings.Load();
        // If Everything is installed but its background client isn't running yet, start it silently
        new EverythingService().EnsureEverythingStarted();
        _mainWindow = new MainWindow(_settings);

        _hooks = new SystemHookService(_settings);
        _hooks.OnToggleRequested += (focusSearch, sx, sy) =>
        {
            Dispatcher.BeginInvoke(() => _mainWindow.ToggleMenu(focusSearch, sx, sy));
        };
        _hooks.OnGlobalMouseDown += (x, y) =>
        {
            Dispatcher.BeginInvoke(() => _mainWindow.HandleGlobalMouseDown(x, y));
        };
        _hooks.Start();

        SetupTrayIcon();

        // Show once on first launch so user sees it immediately
        _mainWindow.ShowMenu(false);
    }

    private Forms.ToolStripMenuItem? _pauseItem;

    public void SetPaused(bool paused)
    {
        _hooks.IsPaused = paused;
        if (_pauseItem != null) _pauseItem.Checked = paused;
        if (paused) Dispatcher.BeginInvoke(() => _mainWindow.HideMenu());
    }

    private void SetupTrayIcon()
    {
        Icon trayIco = SystemIcons.Application;
        try
        {
            string icoPath = System.IO.Path.Combine(AppContext.BaseDirectory, "app.ico");
            if (System.IO.File.Exists(icoPath))
                trayIco = new Icon(icoPath);
        }
        catch { }

        _trayIcon = new Forms.NotifyIcon
        {
            Text = "AnotherEverythingStart (Win / Win+S)",
            Icon = trayIco,
            Visible = true
        };

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open Start / Search", null, (_, _) => Dispatcher.BeginInvoke(() => _mainWindow.ShowMenu(true)));
        menu.Items.Add("Menu & Search Settings", null, (_, _) => Dispatcher.BeginInvoke(() => _mainWindow.OpenSettingsView()));
        menu.Items.Add("Refresh Apps", null, (_, _) => Dispatcher.BeginInvoke(() => _mainWindow.RefreshAppsAndRecent()));
        _pauseItem = new Forms.ToolStripMenuItem("Restore Windows default Start Menu (Paused)");
        _pauseItem.Click += (_, _) => SetPaused(!_hooks.IsPaused);
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                Dispatcher.BeginInvoke(() => _mainWindow.ToggleMenu(true));
        };
    }

    public void ExitApp()
    {
        _hooks?.Dispose();
        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        Shutdown();
    }
}
