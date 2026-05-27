using System.IO;
using System.Windows;
using Paste_AL.Services;
using Paste_AL.Views;
using WpfMedia = System.Windows.Media;
// Resolve ambiguity with WinForms Application
using Application = System.Windows.Application;

namespace Paste_AL;

public partial class App
{
    private HotkeyService? _hotkey;
    private TrayService? _tray;
    private StorageService? _storage;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _storage = new StorageService();
        _hotkey = new HotkeyService(this.Dispatcher);

        var settings = _storage.LoadSettings();
        ApplyTheme(settings);
        ApplyAutoStart(settings.AutoStart);

        var mainWindow = new MainWindow(_storage, _hotkey, settings);
        this.MainWindow = mainWindow;

        // Create HWND without showing the window — fires SourceInitialized for DWM setup
        new System.Windows.Interop.WindowInteropHelper(mainWindow).EnsureHandle();

        // System tray icon
        _tray = new TrayService(
            mainWindow,
            openSettings: () => OpenSettings(mainWindow),
            exitApp: () => ShutdownApp());

        _hotkey.Install();
    }

    private void OpenSettings(MainWindow mainWindow)
    {
        mainWindow.Dispatcher.Invoke(() =>
        {
            // Always load fresh from storage, not a stale captured variable
            var currentSettings = _storage?.LoadSettings() ?? new Models.AppSettings();

            var dialog = new SettingsWindow(currentSettings)
            {
                Owner = mainWindow
            };

            if (dialog.ShowDialog() == true)
            {
                var newSettings = dialog.Result;
                _storage?.SaveSettings(newSettings);
                ApplyTheme(newSettings);
                mainWindow.ApplySettings(newSettings);
                ApplyAutoStart(newSettings.AutoStart);
            }
        });
    }

    private void ApplyTheme(Models.AppSettings settings)
    {
        var color = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(settings.AccentColor);
        Resources["AccentBrush"] = new WpfMedia.SolidColorBrush(color);
        Resources["AccentTextBrush"] = new WpfMedia.SolidColorBrush(System.Windows.Media.Colors.White);
    }

    private void ApplyAutoStart(bool enable)
    {
        try
        {
            string startupDir = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            string shortcutPath = Path.Combine(startupDir, "Paste_AL.lnk");
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;

            if (enable)
            {
                // Create startup shortcut
                Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType)!;
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = exePath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
                shortcut.Description = "Paste_AL - Clipboard Manager";
                shortcut.Save();
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shortcut);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
            else
            {
                if (File.Exists(shortcutPath))
                    File.Delete(shortcutPath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Paste_AL] AutoStart failed: {ex.Message}");
        }
    }

    private void ShutdownApp()
    {
        _hotkey?.Uninstall();
        _tray?.Dispose();
        this.Shutdown();
    }
}
