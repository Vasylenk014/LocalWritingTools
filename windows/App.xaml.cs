using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using WritingTools.Models;
using WritingTools.Services;
using Application = System.Windows.Application;

namespace WritingTools;

public partial class App : Application
{
    private static readonly string LogFile = Path.Combine(Path.GetTempPath(), "WritingTools_log.txt");
    private const string SingleInstanceMutexName = "WritingTools_RyzenAI_FastFlowLM_SingleInstance";
    private const string ActivateInstanceEventName = "WritingTools_RyzenAI_FastFlowLM_ActivateWindow";

    private static void Log(string msg)
    {
        try
        {
            if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 256 * 1024)
            {
                File.WriteAllText(LogFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] Log rotated (capped at 256 KB)\r\n");
            }
            File.AppendAllText(LogFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {msg}\r\n");
        }
        catch { }
    }

    private static Mutex? _mutex;
    private static bool _hasMutex;
    private EventWaitHandle? _activateEvent;
    private RegisteredWaitHandle? _activateWaitRegistration;
    private NotifyIcon? _notifyIcon;
    private MainWindow? _mainWindow;
    private FlmApiService? _flmService;
    private SettingsService? _settingsService;
    private GlobalHotkeyService? _hotkeyService;

    protected override void OnStartup(StartupEventArgs e)
    {
        AppDomain.CurrentDomain.UnhandledException += (s, ev) => Log($"UnhandledException: {ev.ExceptionObject}");
        DispatcherUnhandledException += (s, ev) => { Log($"DispatcherUnhandledException: {ev.Exception}"); };

        Log("App.OnStartup called");

        // Single instance check with seamless IPC window activation instead of an error popup
        _mutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
        _hasMutex = createdNew;

        Log($"Mutex createdNew: {createdNew}");

        if (!createdNew)
        {
            Log("Another instance already running. Signaling existing instance to activate window.");
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ActivateInstanceEventName);
                evt.Set();
            }
            catch (Exception ex)
            {
                Log($"Could not signal existing instance: {ex.Message}");
            }
            Shutdown();
            return;
        }

        // Listen for activation signals when the user launches the shortcut again while minimized to tray
        try
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateInstanceEventName);
            _activateWaitRegistration = ThreadPool.RegisterWaitForSingleObject(
                _activateEvent,
                (state, timedOut) =>
                {
                    if (!timedOut)
                    {
                        Dispatcher.BeginInvoke(() => _mainWindow?.ShowAndActivate());
                    }
                },
                null,
                -1,
                executeOnlyOnce: false
            );
        }
        catch (Exception ex)
        {
            Log($"Failed to register activation wait handle: {ex.Message}");
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        base.OnStartup(e);

        try
        {
            Log("Initializing Services...");
            _settingsService = new SettingsService();
            _flmService = new FlmApiService();
            _hotkeyService = new GlobalHotkeyService();

            Log("Initializing MainWindow...");
            _mainWindow = new MainWindow(_flmService, _settingsService, _hotkeyService);
            _mainWindow.Closed += (s, e) => ExitApplication();

            Log("Setting up SystemTray...");
            SetupSystemTray();

            Log("Showing MainWindow...");
            _mainWindow.ShowAndActivate();
            Log("MainWindow shown successfully.");
        }
        catch (Exception ex)
        {
            Log($"Error in OnStartup: {ex}");
            throw;
        }
    }

    private void SetupSystemTray()
    {
        var penIcon = IconHelper.CreatePenIcon(32);

        _notifyIcon = new NotifyIcon
        {
            Icon = penIcon,
            Text = "Local Writing Tools\nAlt+Shift+G",
            Visible = true
        };

        // Left-click to toggle window
        _notifyIcon.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleMainWindow();
            }
        };

        // Context Menu
        var contextMenu = new ContextMenuStrip();

        var titleItem = new ToolStripMenuItem("Local Writing Tools")
        {
            Font = new Font(contextMenu.Font, System.Drawing.FontStyle.Bold),
            Enabled = false
        };
        contextMenu.Items.Add(titleItem);

        var openItem = new ToolStripMenuItem("Open (Alt+Shift+G)", null, (s, e) => ToggleMainWindow());
        contextMenu.Items.Add(openItem);

        var pinItem = new ToolStripMenuItem("Pin Always on Top")
        {
            Checked = _settingsService?.Settings.AlwaysOnTop ?? false,
            CheckOnClick = true
        };
        pinItem.Click += (s, e) =>
        {
            _mainWindow?.SetAlwaysOnTop(pinItem.Checked);
        };
        contextMenu.Items.Add(pinItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        var autoCopyItem = new ToolStripMenuItem("Auto-Copy Enabled")
        {
            Checked = _settingsService?.Settings.AutoCopy ?? true,
            CheckOnClick = true
        };
        autoCopyItem.Click += (s, e) =>
        {
            if (_settingsService != null)
            {
                _settingsService.Settings.AutoCopy = autoCopyItem.Checked;
                _settingsService.Save();
                if (_mainWindow != null)
                {
                    _mainWindow.ChkAutoCopy.IsChecked = autoCopyItem.Checked;
                }
            }
        };
        contextMenu.Items.Add(autoCopyItem);

        var themeMenu = new ToolStripMenuItem("Theme");
        var themeSysItem = new ToolStripMenuItem("System (Auto)", null, (s, e) => _mainWindow?.SetTheme(AppTheme.System));
        var themeLightItem = new ToolStripMenuItem("Light", null, (s, e) => _mainWindow?.SetTheme(AppTheme.Light));
        var themeDarkItem = new ToolStripMenuItem("Dark", null, (s, e) => _mainWindow?.SetTheme(AppTheme.Dark));
        themeMenu.DropDownItems.Add(themeSysItem);
        themeMenu.DropDownItems.Add(themeLightItem);
        themeMenu.DropDownItems.Add(themeDarkItem);
        contextMenu.Items.Add(themeMenu);

        // Two-way sync: refresh menu checkmarks dynamically whenever tray menu opens
        contextMenu.Opening += (s, e) =>
        {
            autoCopyItem.Checked = _settingsService?.Settings.AutoCopy ?? true;
            pinItem.Checked = _settingsService?.Settings.AlwaysOnTop ?? false;
            var curTheme = _settingsService?.Settings.Theme ?? AppTheme.System;
            themeSysItem.Checked = curTheme == AppTheme.System;
            themeLightItem.Checked = curTheme == AppTheme.Light;
            themeDarkItem.Checked = curTheme == AppTheme.Dark;
        };

        contextMenu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit", null, (s, e) => ExitApplication());
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenuStrip = contextMenu;
    }

    private void ToggleMainWindow()
    {
        if (_mainWindow == null) return;

        if (_mainWindow.WindowState == WindowState.Minimized || !_mainWindow.IsVisible)
        {
            _mainWindow.ShowAndActivate();
        }
        else
        {
            if (_mainWindow.IsActive)
            {
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Activate();
            }
        }
    }

    private void ExitApplication()
    {
        Log("ExitApplication called");
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _hotkeyService?.Dispose();
        _mainWindow?.RequestExit();

        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log($"App.OnExit called with code {e.ApplicationExitCode}");
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        try
        {
            _activateWaitRegistration?.Unregister(null);
            _activateWaitRegistration = null;
            _activateEvent?.Dispose();
            _activateEvent = null;
        }
        catch { }

        if (_hasMutex && _mutex != null)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch { }
        }
        _mutex?.Dispose();
        _mutex = null;

        base.OnExit(e);
    }
}
