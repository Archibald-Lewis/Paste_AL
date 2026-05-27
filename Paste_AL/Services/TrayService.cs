using System.Windows;
using System.Windows.Forms;
using System.Drawing;

namespace Paste_AL.Services;

public class TrayService : IDisposable
{
    private readonly NotifyIcon _trayIcon;
    private readonly Window _mainWindow;
    private readonly Action? _openSettings;
    private readonly Action? _exitApp;

    public TrayService(Window mainWindow, Action? openSettings, Action? exitApp)
    {
        _mainWindow = mainWindow;
        _openSettings = openSettings;
        _exitApp = exitApp;

        using var iconStream = System.Reflection.Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("Paste_AL.app.ico");
        var icon = iconStream != null
            ? new Icon(iconStream)
            : SystemIcons.Application;

        _trayIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "Paste_AL",
            Visible = true
        };

        _trayIcon.MouseClick += OnTrayMouseClick;

        var menu = new ContextMenuStrip();

        var showItem = new ToolStripMenuItem("显示面板");
        showItem.Click += (_, _) => ShowWindow();
        menu.Items.Add(showItem);
        menu.Items.Add(new ToolStripSeparator());

        var settingsItem = new ToolStripMenuItem("设置");
        settingsItem.Click += (_, _) => _openSettings?.Invoke();
        menu.Items.Add(settingsItem);
        menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => _exitApp?.Invoke();
        menu.Items.Add(exitItem);

        _trayIcon.ContextMenuStrip = menu;
    }

    private void OnTrayMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            ShowWindow();
    }

    private void ShowWindow()
    {
        _mainWindow.Dispatcher.Invoke(() =>
        {
            if (_mainWindow.Visibility != Visibility.Visible)
            {
                _mainWindow.Show();
                _mainWindow.Activate();
            }
            else
            {
                _mainWindow.Hide();
            }
        });
    }

    public void UpdateTooltip(string text)
    {
        _trayIcon.Text = text;
    }

    public void Dispose()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
    }
}
